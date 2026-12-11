using Market.Application;
using Market.Domain;
using Market.Web.Caching;
using Market.Web.Catalog;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Category")]
[EnableRateLimiting("dynamic")]
public class CategoryModel(ICatalogQueries catalogQueries) : PageModel
{
    public Category Category { get; private set; } = null!;

    public Paged<Product> Products { get; private set; } = null!;

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = null!;

    public string H1 { get; private set; } = string.Empty;

    public CatalogFacets Facets { get; private set; } = null!;

    public CatalogFilterInput Filter { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(
        string slug, CatalogFilterInput filter, int pageNumber = 1, CancellationToken cancellationToken = default)
    {
        // Категория — прежним запросом (он же проверяет slug), товары — общим ходом списка с фильтрами.
        var result = await catalogQueries.GetCategoryAsync(slug, 1, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        var category = result.Value.Category;
        filter.Parameters = CatalogFilterInput.ParseParameters(Request.Query);
        Filter = filter;
        var listing = await CatalogListing.LoadAsync(catalogQueries, filter, category.Id, sellerId: null, text: null, pageNumber, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }

        Category = category;
        (Products, Facets, Prices) = listing.Value;
        HttpContext.AddCacheTag($"category:{category.Slug.Value}");

        var sellerCount = await catalogQueries.GetCategorySellerCountAsync(category.Id, cancellationToken);
        var snippet = SeoFormulas.Resolve(
            category.Seo,
            SeoFormulas.CategoryTitle(category.Name, sellerCount),
            SeoFormulas.CategoryDescription(category.Name, sellerCount),
            category.Name);
        ViewData["Title"] = snippet.Title;
        ViewData["Description"] = snippet.Description;
        H1 = snippet.H1;
        CatalogListing.ApplyCanonical(ViewData, $"/category/{category.Slug.Value}", filter, pageNumber);

        return Page();
    }
}
