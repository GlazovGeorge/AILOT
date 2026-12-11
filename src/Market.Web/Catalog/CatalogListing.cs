using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Market.Web.Catalog;

/// <summary>
/// Общий ход списка витрины с фильтрами: фасеты → продавец по slug → выборка → цены.
/// Каталог, категория, поиск и страница продавца зовут его, а не повторяют по-своему.
/// </summary>
public static class CatalogListing
{
    /// <summary>
    /// Возвращает <c>null</c>, если запрошенная страница за пределами выборки — страница
    /// отвечает 404, как и раньше при пустой пагинации.
    /// </summary>
    public static async Task<(Paged<Product> Products, CatalogFacets Facets, IReadOnlyDictionary<int, PriceQuote> Prices)?> LoadAsync(
        ICatalogQueries catalogQueries, CatalogFilterInput filter, int? categoryId, int? sellerId, string? text,
        int pageNumber, CancellationToken cancellationToken)
    {
        // Фасеты считаются до выбора продавца: список продавцов панели не должен схлопываться
        // до одного выбранного, а slug из адреса превращается в идентификатор ровно здесь.
        var facets = await catalogQueries.GetFacetsAsync(filter.ToQuery(categoryId, sellerId, text), cancellationToken);
        var resolvedSellerId = sellerId;
        if (resolvedSellerId is null && !string.IsNullOrWhiteSpace(filter.Seller))
        {
            var match = facets.Sellers.FirstOrDefault(s => string.Equals(s.Slug, filter.Seller, StringComparison.OrdinalIgnoreCase));
            resolvedSellerId = match?.Id;
            if (match is not null)
            {
                facets = await catalogQueries.GetFacetsAsync(filter.ToQuery(categoryId, match.Id, text), cancellationToken);
            }
        }

        var products = await catalogQueries.QueryAsync(filter.ToQuery(categoryId, resolvedSellerId, text), pageNumber, cancellationToken);
        if (pageNumber > products.TotalPages)
        {
            return null;
        }

        var prices = await StorefrontPrices.QuoteAsync(catalogQueries, products.Items, cancellationToken);
        return (products, facets, prices);
    }

    /// <summary>
    /// Canonical списка: страница с фильтрами указывает на страницу без них (дубли не
    /// индексируются, docs/SEO.md); без фильтров — прежнее правило номера страницы.
    /// </summary>
    public static void ApplyCanonical(ViewDataDictionary viewData, string basePath, CatalogFilterInput filter, int pageNumber)
    {
        if (filter.IsFiltered)
        {
            viewData["Canonical"] = basePath;
        }
        else if (pageNumber > 1)
        {
            viewData["Canonical"] = $"{basePath}?pageNumber={pageNumber}";
        }
    }
}
