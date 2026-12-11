using Market.Application;
using Market.Domain;
using Market.Web.Caching;
using Market.Web.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Seller")]
[EnableRateLimiting("dynamic")]
public class SellerModel(ISellerQueries sellerQueries, ICatalogQueries catalogQueries) : PageModel
{
    public Seller Seller { get; private set; } = null!;

    public Paged<Product> Products { get; private set; } = null!;

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = null!;

    public CatalogFacets Facets { get; private set; } = null!;

    public CatalogFilterInput Filter { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(
        string slug, CatalogFilterInput filter, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        // Продавец — прежним запросом (проверка slug и состояния), товары — общим ходом списка с фильтрами.
        var result = await sellerQueries.GetSellerAsync(slug, 1, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        var seller = result.Value.Seller;
        Filter = filter;
        var listing = await CatalogListing.LoadAsync(catalogQueries, filter, categoryId: null, seller.Id, text: null, pageNumber, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }

        Seller = seller;
        (Products, Facets, Prices) = listing.Value;
        HttpContext.AddCacheTag($"seller:{seller.Slug.Value}");

        ViewData["Title"] = $"{seller.Name} — товары и условия";
        ViewData["Description"] = !string.IsNullOrWhiteSpace(seller.Description)
            ? seller.Description
            : $"{seller.Name} на маркетплейсе технических изделий — товары, условия оплаты и доставки.";
        CatalogListing.ApplyCanonical(ViewData, $"/seller/{seller.Slug.Value}", filter, pageNumber);

        return Page();
    }
}
