using Market.Application;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Manufacturers")]
[EnableRateLimiting("dynamic")]
public class ManufacturersModel(ICatalogQueries catalogQueries, ISeoRouteQueries seoRoutes) : PageModel
{
    public IReadOnlyList<CatalogFacetManufacturer> Manufacturers { get; private set; } = [];

    public string H1 { get; private set; } = string.Empty;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var facets = await catalogQueries.GetFacetsAsync(new CatalogQuery(), cancellationToken);
        Manufacturers = facets.Manufacturers;

        ViewData["Description"] =
            $"Производители товаров маркетплейса — {Manufacturers.Count}: у каждого своя страница с товарами каталога.";
        H1 = await RouteSeo.ApplyAsync(ViewData, seoRoutes, "/manufacturers", cancellationToken);
    }
}
