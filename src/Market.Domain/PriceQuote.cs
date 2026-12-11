namespace Market.Domain;

/// <summary>
/// Цена к показу на момент запроса — результат <see cref="Product.PriceAt"/>. Единственное место,
/// где считается разница между ценой без скидки и ценой к оплате — цену всегда считает сервер,
/// никогда не браузер.
/// </summary>
public sealed record PriceQuote(long ListPriceKopecks, long DiscountKopecks)
{
    /// <summary>Цена к оплате — <see cref="ListPriceKopecks"/> за вычетом <see cref="DiscountKopecks"/>.</summary>
    public long EffectivePriceKopecks => ListPriceKopecks - DiscountKopecks;

    /// <summary>Скидка сейчас действует.</summary>
    public bool HasDiscount => DiscountKopecks > 0;
}
