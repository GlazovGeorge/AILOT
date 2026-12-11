using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Email;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Telegram;
using Market.Web.ConsoleShell;
using Market.Web.Formatting;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Settings;

[ConsolePermission(ConsolePermissions.SettingsView)]
public class IndexModel(
    ISettingsStore settingsStore, IConsoleAccess consoleAccess, IEmailSender emailSender,
    ITelegramWebhookAdmin telegramWebhookAdmin, IAuditLog auditLog,
    ICatalogCacheInvalidator cacheInvalidator, IOptionsSnapshot<SiteOptions> siteOptions,
    IOptionsSnapshot<EmailOptions> emailOptions, IOptionsSnapshot<OrderNotificationOptions> orderNotificationOptions,
    IOptionsSnapshot<TelegramOptions> telegramOptions, ImageProcessor imageProcessor,
    IOptions<MediaOptions> mediaOptions, IOptions<ImageProcessingOptions> imageProcessingOptions)
    : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanEdit { get; private set; }

    public string? LogoPath { get; private set; }

    [BindProperty]
    public IFormFile? LogoFile { get; set; }

    public bool EmailPasswordSet { get; private set; }

    public string? TestEmailError { get; private set; }

    public bool? TestEmailSent { get; private set; }

    public bool TelegramTokenSet { get; private set; }

    public bool TelegramWebhookSecretSet { get; private set; }

    public string? TelegramWebhookMessage { get; private set; }

    // Nullable — тот же приём, что у TestEmailTo/GeneralInput ниже: на POST сохранения (SaveGeneral/
    // SaveEmail) Tab не приходит ни в форме, ни в query (адрес обработчика — просто ?handler=…), а
    // non-nullable string без значения из любого источника MVC считает отсутствующим и требует его —
    // «The Tab field is required.», хотя своё значение хендлер и так проставляет явно кодом ниже.
    [BindProperty(SupportsGet = true)]
    public string? Tab { get; set; }

    [BindProperty]
    public GeneralInput General { get; set; } = new();

    [BindProperty]
    public EmailInput Email { get; set; } = new();

    [BindProperty]
    public string? TestEmailTo { get; set; }

    [BindProperty]
    public TelegramInput Telegram { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Tab ??= "general";
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        CanEdit = await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken);
        EmailPasswordSet = !string.IsNullOrEmpty(emailOptions.Value.Password);
        TelegramTokenSet = !string.IsNullOrEmpty(telegramOptions.Value.BotToken);
        TelegramWebhookSecretSet = !string.IsNullOrEmpty(telegramOptions.Value.WebhookSecret);
        Telegram = new TelegramInput { BotName = telegramOptions.Value.BotName ?? string.Empty };

        var site = siteOptions.Value;
        LogoPath = site.LogoPath;
        General = new GeneralInput
        {
            BrandName = site.BrandName,
            BrandShortName = site.BrandShortName,
            TagLine = site.TagLine,
            CorporateUrl = site.CorporateUrl ?? string.Empty,
            OwnerEmail = orderNotificationOptions.Value.OwnerEmail ?? string.Empty,
            ConsentText = await settingsStore.GetAsync("Checkout:ConsentText", cancellationToken) ?? string.Empty,
            CookieNoticeText = site.CookieNoticeText,
            CookieNoticePolicyUrl = site.CookieNoticePolicyUrl ?? string.Empty,
        };

        var mail = emailOptions.Value;
        Email = new EmailInput
        {
            Host = mail.Host ?? string.Empty,
            Port = mail.Port,
            FromAddress = mail.FromAddress,
            FromName = mail.FromName,
        };
        TestEmailTo = orderNotificationOptions.Value.OwnerEmail ?? string.Empty;
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostSaveGeneralAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        Tab = "general";
        HasAccess = true;
        CanEdit = true;
        if (!string.IsNullOrWhiteSpace(General.CookieNoticePolicyUrl) && CookieNoticeLink.SafeHref(General.CookieNoticePolicyUrl) is null)
        {
            ModelState.AddModelError(
                "General.CookieNoticePolicyUrl", "Адрес — путь сайта («/page/…») или полный адрес, начинающийся с http:// или https://.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        await settingsStore.SetAsync("Site:BrandName", General.BrandName, userId, cancellationToken);
        await settingsStore.SetAsync("Site:BrandShortName", General.BrandShortName, userId, cancellationToken);
        await settingsStore.SetAsync("Site:TagLine", General.TagLine ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Site:CorporateUrl", General.CorporateUrl ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("OrderNotifications:OwnerEmail", General.OwnerEmail ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Checkout:ConsentText", General.ConsentText ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Site:CookieNoticeText", General.CookieNoticeText ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Site:CookieNoticePolicyUrl", General.CookieNoticePolicyUrl?.Trim() ?? string.Empty, userId, cancellationToken);

        // Бренд виден на каждой кэшированной странице (шапка/подвал/<title>) — точечных тегов
        // для этого нет, полный сброс редкой правки дешевле, чем их придумывать (см. интерфейс).
        await cacheInvalidator.InvalidateSiteAsync(cancellationToken);

        return RedirectToPage(new { tab = "general" });
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostUploadLogoAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        Tab = "general";
        HasAccess = true;
        CanEdit = true;
        var site = siteOptions.Value;
        LogoPath = site.LogoPath;
        General = new GeneralInput
        {
            BrandName = site.BrandName,
            BrandShortName = site.BrandShortName,
            TagLine = site.TagLine,
            CorporateUrl = site.CorporateUrl ?? string.Empty,
            OwnerEmail = orderNotificationOptions.Value.OwnerEmail ?? string.Empty,
            ConsentText = await settingsStore.GetAsync("Checkout:ConsentText", cancellationToken) ?? string.Empty,
            CookieNoticeText = site.CookieNoticeText,
            CookieNoticePolicyUrl = site.CookieNoticePolicyUrl ?? string.Empty,
        };

        if (LogoFile is null || LogoFile.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Выберите файл логотипа.");
            return Page();
        }

        var maxBytes = imageProcessingOptions.Value.MaxUploadBytes;
        if (LogoFile.Length > maxBytes)
        {
            ModelState.AddModelError(string.Empty, $"Файл больше {maxBytes / (1024 * 1024)} МБ.");
            return Page();
        }

        using var stream = new MemoryStream();
        await LogoFile.CopyToAsync(stream, cancellationToken);

        var processed = imageProcessor.ProcessLogoImage(stream.ToArray(), mediaOptions.Value.ImagesRoot, Guid.NewGuid().ToString("N"));
        if (processed is null)
        {
            ModelState.AddModelError(string.Empty, $"Файл «{LogoFile.FileName}» не распознан как изображение.");
            return Page();
        }

        var oldLogoPath = siteOptions.Value.LogoPath;
        await settingsStore.SetAsync("Site:LogoPath", processed, userId, cancellationToken);
        if (!string.IsNullOrEmpty(oldLogoPath))
        {
            imageProcessor.DeleteFile(mediaOptions.Value.ImagesRoot, oldLogoPath);
        }

        await cacheInvalidator.InvalidateSiteAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "LogoUpload", "Site", null, "Логотип площадки загружен"),
            cancellationToken);

        return RedirectToPage(new { tab = "general" });
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostRemoveLogoAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        var oldLogoPath = siteOptions.Value.LogoPath;
        await settingsStore.SetAsync("Site:LogoPath", string.Empty, userId, cancellationToken);
        if (!string.IsNullOrEmpty(oldLogoPath))
        {
            imageProcessor.DeleteFile(mediaOptions.Value.ImagesRoot, oldLogoPath);
        }

        await cacheInvalidator.InvalidateSiteAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "LogoRemove", "Site", null, "Логотип площадки удалён"),
            cancellationToken);

        return RedirectToPage(new { tab = "general" });
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostSaveEmailAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        Tab = "email";
        HasAccess = true;
        CanEdit = true;
        EmailPasswordSet = !string.IsNullOrEmpty(emailOptions.Value.Password);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        await settingsStore.SetAsync("Email:Host", Email.Host ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Email:Port", Email.Port.ToString(), userId, cancellationToken);
        await settingsStore.SetAsync("Email:FromAddress", Email.FromAddress ?? string.Empty, userId, cancellationToken);
        await settingsStore.SetAsync("Email:FromName", Email.FromName ?? string.Empty, userId, cancellationToken);

        return RedirectToPage(new { tab = "email" });
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostSendTestEmailAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        Tab = "email";
        // Своя маленькая форма (только адрес получателя) — Host/Port/FromAddress/FromName сюда
        // не приходят, их показывает уже сохранённое состояние, не набранное в этой отправке.
        var mail = emailOptions.Value;
        Email = new EmailInput { Host = mail.Host ?? string.Empty, Port = mail.Port, FromAddress = mail.FromAddress, FromName = mail.FromName };
        HasAccess = true;
        CanEdit = true;
        EmailPasswordSet = !string.IsNullOrEmpty(mail.Password);

        if (string.IsNullOrWhiteSpace(TestEmailTo))
        {
            TestEmailError = "Укажите адрес для тестового письма.";
            return Page();
        }

        TestEmailSent = await emailSender.SendAsync(
            TestEmailTo, "Тестовое письмо площадки",
            "<p>Если это письмо дошло — настройки почты рабочие.</p>", cancellationToken);
        return Page();
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostSaveTelegramAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        Tab = "telegram";
        HasAccess = true;
        CanEdit = true;
        TelegramTokenSet = !string.IsNullOrEmpty(telegramOptions.Value.BotToken);
        TelegramWebhookSecretSet = !string.IsNullOrEmpty(telegramOptions.Value.WebhookSecret);
        // Не ModelState.IsValid целиком: страница делит ModelState на все вкладки разом,
        // а General/Email несут свои [Required] — тут их не постят вовсе. TelegramInput
        // правил не несёт, проверять нечего.

        await settingsStore.SetAsync("Telegram:BotName", Telegram.BotName ?? string.Empty, userId, cancellationToken);

        return RedirectToPage(new { tab = "telegram" });
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostSetTelegramWebhookAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        var webhookSecret = telegramOptions.Value.WebhookSecret;
        if (string.IsNullOrEmpty(webhookSecret))
        {
            return await RenderTelegramTabAsync("Секрет вебхука не настроен — задайте Telegram:WebhookSecret на сервере.", cancellationToken);
        }

        var webhookUrl = $"{Request.Scheme}://{Request.Host}/telegram/webhook/{webhookSecret}";
        var result = await telegramWebhookAdmin.SetWebhookAsync(webhookUrl, cancellationToken);
        // Без значений ПДн в тексте записи — только исход, не сам адрес с секретом.
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "TelegramWebhookSet", "TelegramWebhook", null,
                result.Succeeded ? "Вебхук установлен" : $"Установка вебхука не удалась: {result.Description}"),
            cancellationToken);

        return await RenderTelegramTabAsync(result.Description, cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.SettingsEdit)]
    public async Task<IActionResult> OnPostCheckTelegramWebhookAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SettingsEdit, cancellationToken))
        {
            return Forbid();
        }

        var result = await telegramWebhookAdmin.GetWebhookInfoAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(userId, User.Identity?.Name ?? userId, "TelegramWebhookCheck", "TelegramWebhook", null,
                result.Succeeded ? "Вебхук проверен" : $"Проверка вебхука не удалась: {result.Description}"),
            cancellationToken);

        return await RenderTelegramTabAsync(result.Description, cancellationToken);
    }

    private async Task<IActionResult> RenderTelegramTabAsync(string message, CancellationToken cancellationToken)
    {
        Tab = "telegram";
        HasAccess = true;
        CanEdit = true;
        TelegramTokenSet = !string.IsNullOrEmpty(telegramOptions.Value.BotToken);
        TelegramWebhookSecretSet = !string.IsNullOrEmpty(telegramOptions.Value.WebhookSecret);
        Telegram = new TelegramInput { BotName = telegramOptions.Value.BotName ?? string.Empty };
        TelegramWebhookMessage = message;
        return Page();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    // Поля объявлены nullable там, где значение по делу необязательно (слоган, сайт компании,
    // адрес копии, текст согласия, SMTP): non-nullable string без явного [Required] всё равно
    // получает от MVC подразумеваемую обязательность (SuppressImplicitRequiredAttributeFor...
    // по умолчанию выключен) — пустое поле такого типа не сохранялось бы вовсе, с непонятной
    // пользователю ошибкой «поле обязательно» там, где карточка прямо разрешает пусто.
    public sealed class GeneralInput
    {
        [Required]
        public string BrandName { get; set; } = string.Empty;

        [Required]
        public string BrandShortName { get; set; } = string.Empty;

        public string? TagLine { get; set; }

        [Url]
        public string? CorporateUrl { get; set; }

        [EmailAddress]
        public string? OwnerEmail { get; set; }

        public string? ConsentText { get; set; }

        public string? CookieNoticeText { get; set; }

        public string? CookieNoticePolicyUrl { get; set; }
    }

    public sealed class EmailInput
    {
        public string? Host { get; set; }

        [Range(1, 65535)]
        public int Port { get; set; } = 587;

        [EmailAddress]
        public string? FromAddress { get; set; }

        public string? FromName { get; set; }
    }

    public sealed class TelegramInput
    {
        public string? BotName { get; set; }
    }
}
