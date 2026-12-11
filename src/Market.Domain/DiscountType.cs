namespace Market.Domain;

/// <summary>Как задано значение скидки акции.</summary>
public enum DiscountType
{
    /// <summary>Значение — проценты от цены без скидки.</summary>
    Percent,

    /// <summary>Значение — фиксированная сумма в копейках.</summary>
    Amount,
}
