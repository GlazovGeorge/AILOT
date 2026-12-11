namespace Market.Domain;

/// <summary>
/// Реферальная программа — учёт привода по ссылке <c>/?ref=код</c>: переходы, регистрации
/// покупателей, заявки продавцов. Вознаграждения нет и не моделируется: платформа денег не видит,
/// правила награды владелец назначит позже по накопленной статистике.
/// </summary>
public sealed class ReferralProgram
{
    /// <summary>
    /// Наименьшая длина кода. Код — секрет ссылки: короткий подбирался бы перебором, и чужие
    /// переходы приписывались бы программе.
    /// </summary>
    public const int MinCodeLength = 16;

    /// <summary>Предел длины кода — длина столбца в БД.</summary>
    public const int MaxCodeLength = 64;

    /// <summary>Предел названия — длина столбца в БД.</summary>
    public const int MaxNameLength = 200;

    /// <summary>Наибольший срок атрибуции в днях.</summary>
    public const int MaxAttributionDays = 365;

    private ReferralProgram()
    {
    }

    /// <summary>Заводит программу — сразу включённой.</summary>
    /// <exception cref="ArgumentException">Название, код, соль, срок атрибуции или период недопустимы.</exception>
    public ReferralProgram(
        string name, string code, string visitorSalt, int attributionDays, DateTime? fromUtc, DateTime? toUtc,
        string? comment, DateTime createdAtUtc)
    {
        SetCode(code);
        if (string.IsNullOrWhiteSpace(visitorSalt))
        {
            throw new ArgumentException("Соль хеша посетителя не может быть пустой.", nameof(visitorSalt));
        }

        VisitorSalt = visitorSalt;
        ApplyDetails(name, attributionDays, fromUtc, toUtc, comment);
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Название — видно только в консоли.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Код ссылки — случайный, только строчные латинские буквы и цифры.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>
    /// Соль хеша адреса посетителя: в БД хранится не адрес, а хеш соли и адреса — по нему считаются
    /// уникальные переходы, сам адрес не восстанавливается без соли.
    /// </summary>
    public string VisitorSalt { get; private set; } = string.Empty;

    /// <summary>Включена ли программа: выключенная не считает переходы и не ставит отметку.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Начало действия; <c>null</c> — с момента создания.</summary>
    public DateTime? FromUtc { get; private set; }

    /// <summary>Конец действия (не включая); <c>null</c> — без конца.</summary>
    public DateTime? ToUtc { get; private set; }

    /// <summary>Сколько дней после перехода регистрация засчитывается программе.</summary>
    public int AttributionDays { get; private set; }

    /// <summary>Комментарий владельца.</summary>
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Момент создания.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Меняет название, срок атрибуции, период и комментарий.</summary>
    /// <exception cref="ArgumentException">Значения недопустимы.</exception>
    public void Update(string name, int attributionDays, DateTime? fromUtc, DateTime? toUtc, string? comment) =>
        ApplyDetails(name, attributionDays, fromUtc, toUtc, comment);

    /// <summary>
    /// Перевыпускает код: старые ссылки перестают работать, накопленная статистика остаётся
    /// за программой.
    /// </summary>
    /// <exception cref="ArgumentException">Код недопустим или совпадает с прежним.</exception>
    public void ReissueCode(string newCode)
    {
        if (string.Equals(newCode, Code, StringComparison.Ordinal))
        {
            throw new ArgumentException("Новый код совпадает с прежним.", nameof(newCode));
        }

        SetCode(newCode);
    }

    /// <summary>Включает программу.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Выключает программу.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Действует ли программа в момент <paramref name="nowUtc"/>: включена и внутри периода.</summary>
    public bool IsOpenAt(DateTime nowUtc) =>
        IsActive && (FromUtc is null || nowUtc >= FromUtc) && (ToUtc is null || nowUtc < ToUtc);

    private void ApplyDetails(string name, int attributionDays, DateTime? fromUtc, DateTime? toUtc, string? comment)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название программы не может быть пустым.", nameof(name));
        }

        if (name.Trim().Length > MaxNameLength)
        {
            throw new ArgumentException($"Название программы — не длиннее {MaxNameLength} символов.", nameof(name));
        }

        if (attributionDays is < 1 or > MaxAttributionDays)
        {
            throw new ArgumentException($"Срок атрибуции — от 1 до {MaxAttributionDays} дней.", nameof(attributionDays));
        }

        if (fromUtc is not null && toUtc is not null && toUtc <= fromUtc)
        {
            throw new ArgumentException("Конец действия должен быть позже начала.", nameof(toUtc));
        }

        Name = name.Trim();
        AttributionDays = attributionDays;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        Comment = comment ?? string.Empty;
    }

    private void SetCode(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length < MinCodeLength || code.Length > MaxCodeLength)
        {
            throw new ArgumentException(
                $"Код программы — от {MinCodeLength} до {MaxCodeLength} символов.", nameof(code));
        }

        if (!code.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9'))
        {
            throw new ArgumentException("Код программы — только строчные латинские буквы и цифры.", nameof(code));
        }

        Code = code;
    }
}
