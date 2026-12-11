using Market.Application;
using Market.Domain;
using Market.Web.Catalog;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

// Поиск не кэшируется никогда: OutputCache сюда намеренно не добавлен.
[EnableRateLimiting("dynamic")]
public class SearchModel(ICatalogQueries catalogQueries, ISeoRouteQueries seoRoutes) : PageModel
{
    private const int MaxQueryLength = 200;

    public string? Query { get; private set; }

    public string H1 { get; private set; } = RouteSeo.DefaultH1("/search");

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public Paged<Product>? Products { get; private set; }

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = new Dictionary<int, PriceQuote>();

    public bool FromAdvice { get; private set; }

    public CatalogFacets? Facets { get; private set; }

    public CatalogFilterInput Filter { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(
        string? q, CatalogFilterInput filter, int pageNumber = 1, bool fromAdvice = false, CancellationToken cancellationToken = default)
    {
        FromAdvice = fromAdvice;
        Filter = filter;
        Query = q?.Trim();
        if (Query is { Length: > MaxQueryLength })
        {
            Query = Query[..MaxQueryLength];
        }

        if (string.IsNullOrWhiteSpace(Query))
        {
            Categories = await catalogQueries.GetCategoriesAsync(cancellationToken);
            // «SEO площадки» относится к самой странице поиска; страница с запросом — свои формулы.
            H1 = await RouteSeo.ApplyAsync(ViewData, seoRoutes, "/search", cancellationToken);
            return Page();
        }

        ViewData["Title"] = $"Поиск: {Query}";
        ViewData["Description"] = $"Результаты поиска по запросу «{Query}» на маркетплейсе технических изделий.";
        ViewData["Canonical"] = $"/search?q={Uri.EscapeDataString(Query)}";

        var listing = await CatalogListing.LoadAsync(catalogQueries, filter, categoryId: null, sellerId: null, Query, pageNumber, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }

        (Products, Facets, Prices) = listing.Value;
        return Page();
    }
}
