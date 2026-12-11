using System.Text.RegularExpressions;

namespace Market.Domain;

/// <summary>
/// Промокод продавца — скидка на его строки заказа по слову, введённому покупателем на оформлении.
/// Как и акция, инструмент продавца на свои товары; действует в период, пока не исчерпан лимит
/// применений. Совместимость с акцией — правило наибольшей скидки (<see cref="Product.PriceAt"/>).
/// </summary>
public sealed partial class PromoCode
{
    public const int MaxCodeLength = 50;
    public const int MaxCommentLength = 500;

    private PromoCode()
    {
    }

    /// <exception cref="ArgumentException">
    /// Код пустой, длиннее предела или содержит что-то кроме букв, цифр и дефиса; конец раньше
    /// начала; скидка отрицательна или процент больше 100; лимит отрицателен.
    /// </exception>
    public PromoCode(
        int sellerId, string code, DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value,
        int maxUses, string comment)
    {
        var normalized = Normalize(code);
        ValidateCode(normalized);
        ValidateDetails(fromUtc, toUtc, discountType, value, maxUses, comment);

        SellerId = sellerId;
        Code = normalized;
        FromUtc = fromUtc;
        ToUtc = toUtc;
        DiscountType = discountType;
        Value = value;
        MaxUses = maxUses;
        Comment = comment.Trim();
        IsActive = true;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Продавец-владелец кода.</summary>
    public int SellerId { get; private set; }

    /// <summary>Слово кода в нормализованном виде — без пробелов по краям, в верхнем регистре.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Начало периода действия.</summary>
    public DateTime FromUtc { get; private set; }

    /// <summary>Конец периода действия.</summary>
    public DateTime ToUtc { get; private set; }

    /// <summary>Как задано значение скидки.</summary>
    public DiscountType DiscountType { get; private set; }

    /// <summary>Значение скидки — проценты (0–100) либо копейки, смотря по <see cref="DiscountType"/>.</summary>
    public long Value { get; private set; }

    /// <summary>Лимит применений; 0 — без лимита.</summary>
    public int MaxUses { get; private set; }

    /// <summary>Сколько оформлений уже применили код.</summary>
    public int Uses { get; private set; }

    /// <summary>Включён ли код продавцом — независимо от периода и лимита.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Заметка продавца для себя — на витрину не попадает.</summary>
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Приводит введённое покупателем или продавцом слово к виду хранения.</summary>
    public static string Normalize(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    /// <exception cref="ArgumentException">
    /// Конец раньше начала, скидка отрицательна или процент больше 100, лимит отрицателен, либо
    /// лимит ниже уже использованного — уменьшать его задним числом нельзя.
    /// </exception>
    public void UpdateDetails(DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value, int maxUses, string comment)
    {
        ValidateDetails(fromUtc, toUtc, discountType, value, maxUses, comment);
        if (maxUses > 0 && maxUses < Uses)
        {
            throw new ArgumentException($"Лимит {maxUses} меньше уже использованного ({Uses}).", nameof(maxUses));
        }

        FromUtc = fromUtc;
        ToUtc = toUtc;
        DiscountType = discountType;
        Value = value;
        MaxUses = maxUses;
        Comment = comment.Trim();
    }

    /// <summary>Включает код.</summary>
    public void Activate() => IsActive = true;

    /// <summary>Выключает код — до конца периода или насовсем.</summary>
    public void Deactivate() => IsActive = false;

    /// <summary>Лимит применений исчерпан.</summary>
    public bool IsExhausted => MaxUses > 0 && Uses >= MaxUses;

    /// <summary>Действует ли код прямо сейчас — включённость, период и лимит разом.</summary>
    public bool IsApplicableAt(DateTime nowUtc) => IsActive && FromUtc <= nowUtc && nowUtc <= ToUtc && !IsExhausted;

    /// <summary>Размер скидки для цены без скидки — не больше самой цены.</summary>
    public long CalculateDiscount(long listPriceKopecks)
    {
        var raw = DiscountType == DiscountType.Percent ? listPriceKopecks * Value / 100 : Value;
        return Math.Clamp(raw, 0, listPriceKopecks);
    }

    private static void ValidateCode(string normalized)
    {
        if (normalized.Length == 0)
        {
            throw new ArgumentException("Код не может быть пустым.", nameof(normalized));
        }

        if (normalized.Length > MaxCodeLength)
        {
            throw new ArgumentException($"Код длиннее {MaxCodeLength} знаков.", nameof(normalized));
        }

        if (!CodePattern().IsMatch(normalized))
        {
            throw new ArgumentException("Код — только буквы, цифры и дефис, без пробелов.", nameof(normalized));
        }
    }

    private static void ValidateDetails(DateTime fromUtc, DateTime toUtc, DiscountType discountType, long value, int maxUses, string comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        if (fromUtc > toUtc)
        {
            throw new ArgumentException("Начало периода не может быть позже конца.", nameof(fromUtc));
        }

        if (value < 0)
        {
            throw new ArgumentException("Скидка не может быть отрицательной.", nameof(value));
        }

        if (discountType == DiscountType.Percent && value > 100)
        {
            throw new ArgumentException("Процентная скидка не может быть больше 100.", nameof(value));
        }

        if (maxUses < 0)
        {
            throw new ArgumentException("Лимит применений не может быть отрицательным.", nameof(maxUses));
        }

        if (comment.Length > MaxCommentLength)
        {
            throw new ArgumentException($"Заметка длиннее {MaxCommentLength} знаков.", nameof(comment));
        }
    }

    [GeneratedRegex(@"^[\p{L}\p{Nd}-]+$")]
    private static partial Regex CodePattern();
}
