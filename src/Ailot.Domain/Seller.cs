namespace Ailot.Domain;

/// <summary>
/// Продавец маркетплейса. Первоклассная сущность: у каждого товара ровно один владелец,
/// а условия оплаты и доставки — его собственные, а не платформы.
/// </summary>
public sealed class Seller
{
    private Seller()
    {
    }

    /// <summary>Создаёт продавца. Новый продавец активен сразу, без учётной записи.</summary>
    /// <exception cref="ArgumentException">Название пустое.</exception>
    public Seller(Slug slug, string name, string description, string paymentTerms, string deliveryTerms)
        : this(slug, name, description, paymentTerms, deliveryTerms, SellerState.Active, userId: null)
    {
    }

    /// <summary>
    /// Заявка на регистрацию: продавец приходит через форму, а не заводится администратором —
    /// состояние <see cref="SellerState.Pending"/>, условия оплаты и доставки заполнятся позже,
    /// в профиле (их источник — саморегистрация не знает, а не придумывает).
    /// </summary>
    /// <exception cref="ArgumentException">Название пустое или учётная запись не указана.</exception>
    public static Seller Register(Slug slug, string name, string description, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Заявка на регистрацию требует учётной записи.", nameof(userId));
        }

        return new Seller(slug, name, description, paymentTerms: string.Empty, deliveryTerms: string.Empty, SellerState.Pending, userId);
    }

    private Seller(
        Slug slug, string name, string description, string paymentTerms, string deliveryTerms,
        SellerState state, string? userId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название продавца не может быть пустым.", nameof(name));
        }

        Slug = slug ?? throw new ArgumentNullException(nameof(slug));
        Name = name;
        Description = description;
        PaymentTerms = paymentTerms;
        DeliveryTerms = deliveryTerms;
        State = state;
        UserId = userId;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>URL-адрес страницы продавца.</summary>
    public Slug Slug { get; private set; } = null!;

    /// <summary>Название продавца.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Описание продавца.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Отрасли, в которых работает исполнитель: основа подбора по отрасли.</summary>
    public string? Industries { get; private set; }

    /// <summary>Стек технологий исполнителя: основа подбора по стеку.</summary>
    public string? Stack { get; private set; }

    /// <summary>Заполняет отрасли и стек профиля — без них подбор по отрасли и стеку невозможен.</summary>
    public void SetProfile(string? industries, string? stack)
    {
        Industries = string.IsNullOrWhiteSpace(industries) ? null : industries.Trim();
        Stack = string.IsNullOrWhiteSpace(stack) ? null : stack.Trim();
    }

    /// <summary>Момент проверки исполнителя по открытым данным; <c>null</c> — не проверен.</summary>
    public DateTime? VerifiedAtUtc { get; private set; }

    /// <summary>Отмечает исполнителя проверенным: бейдж «компания проверена» в каталоге и подборе.</summary>
    public void Verify(DateTime verifiedAtUtc)
    {
        VerifiedAtUtc = verifiedAtUtc;
    }

    /// <summary>Снимает отметку проверки — исполнитель снова не проверен.</summary>
    public void Unverify() => VerifiedAtUtc = null;

    /// <summary>Условия оплаты — свободный текст, задаёт сам продавец.</summary>
    public string PaymentTerms { get; private set; } = string.Empty;

    /// <summary>Условия доставки — свободный текст, задаёт сам продавец.</summary>
    public string DeliveryTerms { get; private set; } = string.Empty;

    /// <summary>Состояние в цикле саморегистрации и модерации. На витрине виден только <see cref="SellerState.Active"/>.</summary>
    public SellerState State { get; private set; }

    /// <summary>
    /// Учётная запись, связанная с продавцом — ровно одна, когда продавец пришёл саморегистрацией.
    /// Пусто у продавцов, заведённых без учётной записи (импорт, тестовый набор).
    /// </summary>
    public string? UserId { get; private set; }

    /// <summary>Момент создания записи — дата подачи заявки для консоли владельца.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Идентификатор чата Telegram-бота — есть, только пока продавец привязан.</summary>
    public long? TelegramChatId { get; private set; }

    /// <summary>
    /// Реферальная программа, по ссылке которой пришла заявка; <c>null</c> — без программы.
    /// Ставится один раз — первая атрибуция не перезаписывается.
    /// </summary>
    public int? ReferralProgramId { get; private set; }

    /// <summary>Одноразовый код привязки, ждущий команды <c>/start</c> в боте — не выводится из <see cref="Id"/>.</summary>
    public string? TelegramLinkCode { get; private set; }

    /// <summary>Момент, после которого <see cref="TelegramLinkCode"/> больше не принимается.</summary>
    public DateTime? TelegramLinkCodeExpiresAtUtc { get; private set; }

    /// <summary>
    /// Путь (от корня каталога изображений) к логотипу продавца — <c>null</c>, пока не загружен;
    /// плитка и страница продавца в этом случае показывают заглушку с инициалом.
    /// </summary>
    public string? LogoPath { get; private set; }

    /// <summary>
    /// Обновляет название, описание и условия оплаты/доставки продавца — весь профиль разом.
    /// Условия оплаты и доставки — простой текст, не HTML (кабинет их так и показывает покупателю:
    /// единственный способ не заводить второй санитайзер). Импорт каталога передаёт сюда те же
    /// значения, что уже были, — источник импорта их не знает и не переопределяет.
    /// </summary>
    /// <exception cref="ArgumentException">Название пустое.</exception>
    public void UpdateProfile(string name, string description, string paymentTerms, string deliveryTerms)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название продавца не может быть пустым.", nameof(name));
        }

        Name = name;
        Description = description;
        PaymentTerms = paymentTerms;
        DeliveryTerms = deliveryTerms;
    }

    /// <summary>
    /// Привязывает учётную запись к продавцу, заведённому без неё (импорт каталога, ручное
    /// заведение). Продавец с учётной записью второй не получает — кабинет принадлежит ровно
    /// одному входу; сменить владельца кабинета можно только через отвязку, которой нет намеренно.
    /// </summary>
    /// <exception cref="ArgumentException">Учётная запись не указана.</exception>
    /// <exception cref="InvalidOperationException">У продавца уже есть учётная запись.</exception>
    public void AttachAccount(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Учётная запись не указана.", nameof(userId));
        }

        if (UserId is not null)
        {
            throw new InvalidOperationException("У продавца уже есть учётная запись.");
        }

        UserId = userId;
    }

    /// <summary>Одобряет заявку: <see cref="SellerState.Pending"/> → <see cref="SellerState.Active"/>.</summary>
    /// <exception cref="InvalidOperationException">Заявка не в состоянии ожидания.</exception>
    public void Approve()
    {
        if (State != SellerState.Pending)
        {
            throw new InvalidOperationException("Одобрить можно только заявку, ожидающую рассмотрения.");
        }

        State = SellerState.Active;
    }

    /// <summary>Отклоняет заявку: <see cref="SellerState.Pending"/> → <see cref="SellerState.Rejected"/>.</summary>
    /// <exception cref="InvalidOperationException">Заявка не в состоянии ожидания.</exception>
    public void Reject()
    {
        if (State != SellerState.Pending)
        {
            throw new InvalidOperationException("Отклонить можно только заявку, ожидающую рассмотрения.");
        }

        State = SellerState.Rejected;
    }

    /// <summary>Засчитывает заявку реферальной программе — только если ещё не засчитана.</summary>
    public void AttributeReferral(int referralProgramId) => ReferralProgramId ??= referralProgramId;

    /// <summary>
    /// Блокирует продавца: <see cref="SellerState.Active"/> → <see cref="SellerState.Blocked"/>.
    /// Причина блокировки не хранится на самом продавце — она попадает в аудит и в письмо,
    /// не в состав его профиля.
    /// </summary>
    /// <exception cref="InvalidOperationException">Продавец не активен.</exception>
    public void Block()
    {
        if (State != SellerState.Active)
        {
            throw new InvalidOperationException("Заблокировать можно только активного продавца.");
        }

        State = SellerState.Blocked;
    }

    /// <summary>Возвращает продавца из блокировки: <see cref="SellerState.Blocked"/> → <see cref="SellerState.Active"/>.</summary>
    /// <exception cref="InvalidOperationException">Продавец не заблокирован.</exception>
    public void Unblock()
    {
        if (State != SellerState.Blocked)
        {
            throw new InvalidOperationException("Разблокировать можно только заблокированного продавца.");
        }

        State = SellerState.Active;
    }

    /// <summary>
    /// Заводит новый одноразовый код привязки Telegram, затирая прежний, если он ещё не был
    /// использован — у продавца одновременно ждёт не больше одного кода.
    /// </summary>
    /// <exception cref="ArgumentException">Код пустой.</exception>
    public void IssueTelegramLinkCode(string code, DateTime expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Код привязки не может быть пустым.", nameof(code));
        }

        TelegramLinkCode = code;
        TelegramLinkCodeExpiresAtUtc = expiresAtUtc;
    }

    /// <summary>
    /// Подтверждает код и привязывает чат бота — код одноразовый, гасится сразу же вне зависимости
    /// от дальнейшего использования.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Идентификатор чата не положителен.</exception>
    public void LinkTelegram(long chatId)
    {
        if (chatId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chatId), "Идентификатор чата должен быть положительным.");
        }

        TelegramChatId = chatId;
        TelegramLinkCode = null;
        TelegramLinkCodeExpiresAtUtc = null;
    }

    /// <summary>Отвязывает бота — код привязки тоже сбрасывается, старый код повторно не действует.</summary>
    public void UnlinkTelegram()
    {
        TelegramChatId = null;
        TelegramLinkCode = null;
        TelegramLinkCodeExpiresAtUtc = null;
    }

    /// <summary>Задаёт путь к загруженному логотипу — файл на диске кладёт вызывающая сторона.</summary>
    /// <exception cref="ArgumentException">Путь пустой.</exception>
    public void SetLogo(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Путь к логотипу не может быть пустым.", nameof(relativePath));
        }

        LogoPath = relativePath;
    }

    /// <summary>Снимает логотип — сам файл удаляет вызывающая сторона.</summary>
    public void RemoveLogo() => LogoPath = null;
}
