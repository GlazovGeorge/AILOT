namespace Market.Domain;

/// <summary>
/// Клиентская запись платформы — заводится автоматически при оформлении заказа (привязка по
/// нормализованным почте/телефону) или вручную в консоли. Почта и телефон необязательны сами
/// по себе, но нормализованные значения (<see cref="NormalizedEmail"/>/<see cref="NormalizedPhone"/>)
/// — то, по чему ищут совпадение.
/// </summary>
public sealed class Customer
{
    /// <summary>Предел длины причины блокировки — длина столбца в БД.</summary>
    public const int BlockReasonMaxLength = 1000;

    /// <summary>Предел длины типа проверенного документа — длина столбца в БД.</summary>
    public const int DocumentCheckTypeMaxLength = 100;

    private Customer()
    {
    }

    /// <summary>Создаёт клиентскую запись. Новая запись активна сразу, без согласия.</summary>
    /// <exception cref="ArgumentException">Имя пустое.</exception>
    public Customer(string name, string? email, string? phone, string? comment)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Имя клиента не может быть пустым.", nameof(name));
        }

        Name = name;
        SetContactInternal(email, phone);
        Comment = comment ?? string.Empty;
        Status = CustomerStatus.Active;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Имя клиента.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Почта, как её ввели.</summary>
    public string? Email { get; private set; }

    /// <summary>Почта в нижнем регистре — по ней ищут совпадение с заказом.</summary>
    public string? NormalizedEmail { get; private set; }

    /// <summary>Телефон, как его ввели.</summary>
    public string? Phone { get; private set; }

    /// <summary>Только цифры телефона — по ним ищут совпадение с заказом.</summary>
    public string? NormalizedPhone { get; private set; }

    /// <summary>Статус — активна, заблокирована или в архиве.</summary>
    public CustomerStatus Status { get; private set; }

    /// <summary>Комментарий консоли.</summary>
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Момент создания записи.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Момент согласия на обработку данных. <c>null</c>, если согласия ещё нет — согласие
    /// без основания (<see cref="ConsentBasis"/>) не существует, оба поля заполняются парой.
    /// </summary>
    public DateTime? ConsentAtUtc { get; private set; }

    /// <summary>Источник согласия (например, «оформление заказа №…»). Пара с <see cref="ConsentAtUtc"/>.</summary>
    public string? ConsentBasis { get; private set; }

    /// <summary>
    /// Учётная запись Identity, привязанная к этой клиентской записи (покупатель вошёл и
    /// подтвердил почту) — <c>null</c>, пока клиент известен только по гостевым заказам.
    /// </summary>
    public string? UserId { get; private set; }

    /// <summary>Причина блокировки, указанная в консоли; <c>null</c>, пока клиент не заблокирован.</summary>
    public string? BlockReason { get; private set; }

    /// <summary>Момент блокировки; <c>null</c>, пока клиент не заблокирован.</summary>
    public DateTime? BlockedAtUtc { get; private set; }

    /// <summary>
    /// Тип проверенного документа (короткий текст, например «паспорт»). Сами документы не хранятся —
    /// это отметка о проверке, а не архив. <c>null</c>, пока проверки не было.
    /// </summary>
    public string? DocumentCheckType { get; private set; }

    /// <summary>Момент отметки проверки документов. Заполняется вместе с типом и автором.</summary>
    public DateTime? DocumentCheckAtUtc { get; private set; }

    /// <summary>Снимок имени сотрудника, отметившего проверку, — как в журнале действий.</summary>
    public string? DocumentCheckByUserName { get; private set; }

    /// <summary>
    /// Реферальная программа, которой засчитана регистрация покупателя; <c>null</c> — без программы.
    /// Ставится один раз: повторная регистрация того же клиента не засчитывается заново.
    /// </summary>
    public int? ReferralProgramId { get; private set; }

    /// <summary>Засчитывает регистрацию реферальной программе — только если ещё не засчитана.</summary>
    public void AttributeReferral(int referralProgramId) => ReferralProgramId ??= referralProgramId;

    /// <summary>Обновляет имя и контакты клиента.</summary>
    /// <exception cref="ArgumentException">Имя пустое.</exception>
    public void UpdateProfile(string name, string? email, string? phone, string? comment)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Имя клиента не может быть пустым.", nameof(name));
        }

        Name = name;
        SetContactInternal(email, phone);
        Comment = comment ?? string.Empty;
    }

    /// <summary>
    /// Записывает согласие на обработку данных — оба значения обязательны вместе: согласие
    /// без основания не существует.
    /// </summary>
    /// <exception cref="ArgumentException">Основание согласия пустое.</exception>
    public void SetConsent(DateTime consentAtUtc, string consentBasis)
    {
        if (string.IsNullOrWhiteSpace(consentBasis))
        {
            throw new ArgumentException("Основание согласия не может быть пустым.", nameof(consentBasis));
        }

        ConsentAtUtc = consentAtUtc;
        ConsentBasis = consentBasis;
    }

    /// <summary>
    /// Привязывает учётную запись покупателя к этой клиентской записи — один раз, при подтверждении
    /// почты регистрации.
    /// </summary>
    /// <exception cref="ArgumentException">Идентификатор пустой.</exception>
    /// <exception cref="InvalidOperationException">Запись уже привязана к другой учётной записи.</exception>
    public void LinkUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Идентификатор учётной записи не может быть пустым.", nameof(userId));
        }

        if (UserId is not null && UserId != userId)
        {
            throw new InvalidOperationException("Клиентская запись уже привязана к другой учётной записи.");
        }

        UserId = userId;
    }

    /// <summary>Отвязывает учётную запись — при самостоятельном удалении покупателем.</summary>
    public void UnlinkUser() => UserId = null;

    /// <summary>
    /// Блокирует клиента: <see cref="CustomerStatus.Active"/> → <see cref="CustomerStatus.Blocked"/>.
    /// Причина обязательна.
    /// </summary>
    /// <exception cref="ArgumentException">Причина пустая или длиннее <see cref="BlockReasonMaxLength"/>.</exception>
    /// <exception cref="InvalidOperationException">Клиент не активен (уже заблокирован или в архиве).</exception>
    public void Block(string reason, DateTime blockedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Причина блокировки обязательна.", nameof(reason));
        }

        if (reason.Trim().Length > BlockReasonMaxLength)
        {
            throw new ArgumentException($"Причина блокировки — не длиннее {BlockReasonMaxLength} символов.", nameof(reason));
        }

        if (Status != CustomerStatus.Active)
        {
            throw new InvalidOperationException("Заблокировать можно только активного клиента.");
        }

        Status = CustomerStatus.Blocked;
        BlockReason = reason.Trim();
        BlockedAtUtc = blockedAtUtc;
    }

    /// <summary>
    /// Снимает блокировку: <see cref="CustomerStatus.Blocked"/> → <see cref="CustomerStatus.Active"/>;
    /// причина и момент блокировки стираются.
    /// </summary>
    /// <exception cref="InvalidOperationException">Клиент не заблокирован.</exception>
    public void Unblock()
    {
        if (Status != CustomerStatus.Blocked)
        {
            throw new InvalidOperationException("Клиент не заблокирован.");
        }

        Status = CustomerStatus.Active;
        BlockReason = null;
        BlockedAtUtc = null;
    }

    /// <summary>
    /// Отмечает проверку документов: тип, момент и автор — тройкой. Повторная отметка заменяет
    /// прежнюю. Статус клиента не меняется — проверка и блокировка независимы.
    /// </summary>
    /// <exception cref="ArgumentException">Тип документа или имя автора пустые; тип длиннее <see cref="DocumentCheckTypeMaxLength"/>.</exception>
    public void MarkDocumentsChecked(string documentType, DateTime checkedAtUtc, string checkedByUserName)
    {
        if (string.IsNullOrWhiteSpace(documentType))
        {
            throw new ArgumentException("Укажите, какой документ проверен.", nameof(documentType));
        }

        if (documentType.Trim().Length > DocumentCheckTypeMaxLength)
        {
            throw new ArgumentException($"Тип документа — не длиннее {DocumentCheckTypeMaxLength} символов.", nameof(documentType));
        }

        if (string.IsNullOrWhiteSpace(checkedByUserName))
        {
            throw new ArgumentException("Не указан сотрудник, отметивший проверку.", nameof(checkedByUserName));
        }

        DocumentCheckType = documentType.Trim();
        DocumentCheckAtUtc = checkedAtUtc;
        DocumentCheckByUserName = checkedByUserName;
    }

    /// <summary>Отправляет запись в архив.</summary>
    public void Archive() => Status = CustomerStatus.Archived;

    /// <summary>Возвращает запись из архива.</summary>
    public void Activate() => Status = CustomerStatus.Active;

    private void SetContactInternal(string? email, string? phone)
    {
        Email = email;
        NormalizedEmail = ContactNormalizer.NormalizeEmail(email);
        Phone = phone;
        NormalizedPhone = ContactNormalizer.NormalizePhone(phone);
    }
}
