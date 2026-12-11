using System.Xml.Linq;
using Market.Application;

namespace Market.Web.Routing;

/// <summary>
/// Строит <c>sitemap.xml</c> по составу из <c>docs/SEO.md</c> — только адреса, реально отвечающие
/// 200 (активные категории/товары/продавцы/страницы, тот же фильтр, что уже держит витрину).
/// </summary>
internal static class SitemapBuilder
{
    private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static async Task<string> BuildAsync(
        string baseUrl, ICatalogQueries catalogQueries, ISellerQueries sellerQueries,
        IInfoPageQueries infoPageQueries, CancellationToken cancellationToken)
    {
        var categories = await catalogQueries.GetCategoriesAsync(cancellationToken);
        var productSlugs = await catalogQueries.GetActiveProductSlugsAsync(cancellationToken);
        var sellers = await sellerQueries.GetActiveSellersAsync(cancellationToken);
        var pages = await infoPageQueries.GetActiveNavItemsAsync(cancellationToken);

        var urls = new List<string> { "/", "/catalog", "/sellers", "/search" };
        urls.AddRange(categories.Select(c => $"/category/{c.Slug.Value}"));
        urls.AddRange(productSlugs.Select(slug => $"/product/{slug}"));
        urls.AddRange(sellers.Select(s => $"/seller/{s.Seller.Slug.Value}"));
        urls.AddRange(pages.Select(p => $"/page/{p.Slug}"));

        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(
                Ns + "urlset",
                urls.Select(path => new XElement(Ns + "url", new XElement(Ns + "loc", baseUrl + path)))));

        return document.Declaration + "\n" + document.ToString(SaveOptions.DisableFormatting);
    }
}
