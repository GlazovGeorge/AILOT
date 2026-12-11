using Market.Application;
using Market.Domain;
using Market.Web.Catalog;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Catalog")]
[EnableRateLimiting("dynamic")]
public class CatalogModel(ICatalogQueries catalogQueries, ISellerQueries sellerQueries, ISeoRouteQueries seoRoutes) : PageModel
{
    public string H1 { get; private set; } = string.Empty;

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public Paged<Product> Products { get; private set; } = null!;

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = null!;

    public CatalogFacets Facets { get; private set; } = null!;

    public CatalogFilterInput Filter { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(
        CatalogFilterInput filter, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        Filter = filter;
        Categories = await catalogQueries.GetCategoriesAsync(cancellationToken);

        var listing = await CatalogListing.LoadAsync(catalogQueries, filter, categoryId: null, sellerId: null, text: null, pageNumber, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }

        (Products, Facets, Prices) = listing.Value;

        var sellerCount = await sellerQueries.GetActiveSellerCountAsync(cancellationToken);
        ViewData["Description"] = $"Все категории маркетплейса технических изделий: {Categories.Count} категорий, {sellerCount} продавцов.";
        H1 = await RouteSeo.ApplyAsync(ViewData, seoRoutes, "/catalog", cancellationToken);
        CatalogListing.ApplyCanonical(ViewData, "/catalog", filter, pageNumber);

        return Page();
    }
}
