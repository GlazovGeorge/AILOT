using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

/// <summary>
/// Оформление заказа — гостевое (четыре поля и согласие) или под учётной записью покупателя
/// (контакты подставлены из профиля, согласие уже дано при регистрации). Разметка не показывает
/// форму, пока клиентский скрипт не подтвердит, что в корзине есть доступные строки — сама корзина
/// живёт в <c>localStorage</c> и серверу на GET не видна (тем же приёмом, что страница корзины).
/// </summary>
[AllowAnonymous]
[EnableRateLimiting("order")]
public sealed class CheckoutModel(
    ICartPricingService cartPricing, IOrderPlacement orderPlacement, IOrderNotificationService orderNotifications,
    IBuyerAccountService buyerAccounts, ISettingsStore settings, ILogger<CheckoutModel> logger)
    : PageModel
{
    // Рабочая формулировка — окончательный текст согласия ещё предстоит утвердить владельцу.
    // Разметка ниже помечает его как временный.
    private const string DefaultConsentText =
        "Соглашаюсь на обработку персональных данных для оформления и передачи заказа продавцам.";

    [BindProperty]
    public InputModel Input { get; set; } = new();

    /// <summary>Причины отказа последней сверки — пусто, если сверка ещё не выполнялась или прошла успешно.</summary>
    public IReadOnlyList<string> ChangeNotices { get; private set; } = [];

    public string ConsentText { get; private set; } = DefaultConsentText;

    /// <summary>Оформляет вошедший покупатель — форма прячет чекбокс согласия и поле почты для правки.</summary>
    public bool IsBuyer { get; private set; }

    /// <summary>
    /// Клиентская запись вошедшего покупателя заблокирована консолью — разметка вместо формы
    /// показывает отказ, а отправка формы заказ не создаёт.
    /// </summary>
    public bool IsBlockedBuyer { get; private set; }

    /// <summary>Момент согласия, данного при регистрации, — показывается вместо чекбокса.</summary>
    public DateTime? BuyerConsentAtUtc { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ConsentText = await settings.GetAsync("Checkout:ConsentText", cancellationToken) ?? DefaultConsentText;
        // Ссылка оформления выдаётся форме заранее: повторная отправка той же формы возвращает
        // уже созданные заказы, а не создаёт вторые.
        Input.Reference = Guid.NewGuid();

        var profile = await LoadBuyerProfileAsync(cancellationToken);
        if (profile is { IsBlocked: true })
        {
            IsBlockedBuyer = true;
            return;
        }

        if (profile is not null)
        {
            IsBuyer = true;
            BuyerConsentAtUtc = profile.ConsentAtUtc;
            Input.Name = profile.Name;
            Input.Phone = profile.Phone ?? string.Empty;
            Input.Email = profile.Email ?? string.Empty;
        }
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ConsentText = await settings.GetAsync("Checkout:ConsentText", cancellationToken) ?? DefaultConsentText;

        var profile = await LoadBuyerProfileAsync(cancellationToken);
        if (profile is { IsBlocked: true })
        {
            // Сессия открыта до блокировки — отказ здесь, а не только на входе: заказ не создаётся.
            IsBlockedBuyer = true;
            return Page();
        }

        int? customerId = null;
        if (profile is not null)
        {
            IsBuyer = true;
            BuyerConsentAtUtc = profile.ConsentAtUtc;
            customerId = profile.Id;
        }

        if (!string.IsNullOrEmpty(Input.Website))
        {
            // Ловушка-honeypot заполнена — ответ как у успеха (тот же редирект, что при реальном
            // оформлении), заказ не создаётся.
            return RedirectToPage("CheckoutDone", new { reference = Guid.NewGuid() });
        }

        if (customerId is null && !Input.ConsentAccepted)
        {
            // Вошедший покупатель согласие уже дал при регистрации — чекбокса для него в разметке
            // нет вовсе, проверять здесь нечего.
            ModelState.AddModelError("Input.ConsentAccepted", "Нужно согласие на обработку персональных данных.");
        }

        if (Input.Items.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Корзина пуста — оформлять нечего.");
        }

        if (!ModelState.IsValid)
        {
            // Ошибки контактов/согласия/промокода — поля шага 1, туда и возвращаем.
            Input.Step = 1;
            return Page();
        }

        var requests = Input.Items
            .Select(i => new CartLineRequest(i.ProductId, i.VariantId, i.Quantity))
            .ToList();

        var summary = await cartPricing.CalculateAsync(requests, cancellationToken);
        var reconciliation = CheckoutCalculator.Reconcile(requests, summary);

        if (!reconciliation.CanPlace)
        {
            ChangeNotices = reconciliation.Messages;
            Input.Step = 2;
            return Page();
        }

        var contact = new CustomerContact(Input.Name, Input.Phone, Input.Email, Input.Comment ?? string.Empty);
        var items = Input.Items
            .Select(i => new CartItem(i.ProductId, i.VariantId, i.Quantity))
            .ToList();

        PlacedCheckout placed;
        try
        {
            placed = await orderPlacement.PlaceAsync(contact, items, customerId, Input.Reference, Input.PromoCode, cancellationToken);
        }
        catch (PromoCodeRejectedException ex)
        {
            ModelState.AddModelError("Input.PromoCode", ex.Message);
            Input.Step = 1;
            return Page();
        }
        catch (InvalidOperationException ex)
        {
            // Крайне узкое окно: состав изменился между сверкой строкой выше и записью транзакции.
            logger.LogWarning(ex, "Оформление отклонено на записи после успешной сверки.");
            ChangeNotices = ["Состав заказа изменился прямо сейчас — проверьте корзину и попробуйте снова."];
            Input.Step = 2;
            return Page();
        }

        // Уведомления — после фиксации транзакции заказа (PlaceAsync её уже закрыл), никогда
        // внутри неё; неудача отправки не отменяет и не портит уже созданный заказ.
        try
        {
            var doneUrl = Url.Page(
                "/CheckoutDone", pageHandler: null, values: new { reference = placed.Reference },
                protocol: Request.Scheme)!;
            await orderNotifications.NotifyAsync(placed.Reference, doneUrl, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось разослать уведомления об оформлении {Reference}.", placed.Reference);
        }

        // PRG — редирект после успеха предотвращает повторный заказ по F5.
        return RedirectToPage("CheckoutDone", new { reference = placed.Reference });
    }

    /// <summary>
    /// Профиль вошедшего покупателя, либо <c>null</c> для гостя или для другой роли (продавец,
    /// владелец) — им чекаут не адресован, но маршрут для них не закрыт.
    /// </summary>
    private async Task<BuyerProfile?> LoadBuyerProfileAsync(CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true || !User.IsInRole(IdentityRoles.Buyer))
        {
            return null;
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        return await buyerAccounts.GetProfileAsync(userId, cancellationToken);
    }

    public sealed class InputModel
    {
        [Required]
        [Display(Name = "Имя")]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Телефон")]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Почта")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Комментарий")]
        public string? Comment { get; set; }

        /// <summary>Пятое, необязательное поле формы — единственное расширение состава полей.</summary>
        [Display(Name = "Промокод")]
        public string? PromoCode { get; set; }

        /// <summary>Ссылка оформления, выданная при открытии формы, — защита от двойной отправки.</summary>
        public Guid Reference { get; set; }

        /// <summary>
        /// Шаг формы («1» — контакты, «2» — проверка состава) — состояние держит сама форма,
        /// без сессии (задача 111); сервер его не проверяет, только эхом возвращает при
        /// повторном показе страницы после отказа валидации.
        /// </summary>
        public int Step { get; set; } = 1;

        [Display(Name = "Согласие на обработку данных")]
        public bool ConsentAccepted { get; set; }

        /// <summary>
        /// Ловушка-honeypot: <c>string?</c>, не <c>string</c> — на non-nullable ASP.NET Core неявно
        /// требует заполнения, и честная пустая отправка отклоняется.
        /// </summary>
        public string? Website { get; set; }

        /// <summary>
        /// Состав корзины — идентификаторы и количества, ровно как в <c>localStorage</c>.
        /// Цены здесь нет вовсе: сумму, наличие и продавца сервер берёт из БД.
        /// </summary>
        public List<CartItemInput> Items { get; set; } = [];
    }

    public sealed class CartItemInput
    {
        public int ProductId { get; set; }

        public int? VariantId { get; set; }

        public int Quantity { get; set; }
    }
}
