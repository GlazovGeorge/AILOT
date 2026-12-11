using Market.Application;
using Market.Domain;

namespace Market.Web.Catalog;

/// <summary>
/// Цена к показу для товаров витрины — списков и карточки — из одного места, чтобы плитка,
/// карточка и разметка не могли разойтись между собой.
/// </summary>
internal static class StorefrontPrices
{
    /// <summary>
    /// Котировка каждого товара на текущий момент по его включённым акциям. Товар с вариантами
    /// котируется без скидки: акция действует только на цену товара без вариантов, а на карточке
    /// вариант выбран всегда — показать скидку значило бы обещать цену, которой в корзине не будет.
    /// </summary>
    public static async Task<IReadOnlyDictionary<int, PriceQuote>> QuoteAsync(
        ICatalogQueries catalogQueries, IEnumerable<Product> products, CancellationToken cancellationToken)
    {
        var list = products.DistinctBy(p => p.Id).ToList();
        if (list.Count == 0)
        {
            return new Dictionary<int, PriceQuote>();
        }

        var ids = list.Select(p => p.Id).ToList();
        var promotions = await catalogQueries.GetPromotionsForProductsAsync(ids, cancellationToken);
        var withVariants = await catalogQueries.GetProductIdsWithVariantsAsync(ids, cancellationToken);
        var now = DateTime.UtcNow;

        return list.ToDictionary(
            p => p.Id,
            p => withVariants.Contains(p.Id)
                ? new PriceQuote(p.PriceKopecks, 0)
                : p.PriceAt(now, promotions.GetValueOrDefault(p.Id, [])));
    }
}
