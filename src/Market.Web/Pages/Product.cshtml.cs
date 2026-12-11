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

[OutputCache(PolicyName = "Product")]
[EnableRateLimiting("dynamic")]
public class ProductModel(ICatalogQueries catalogQueries, IReviewService reviews, IProductQuestionService questions) : PageModel
{
    public Product Product { get; private set; } = null!;

    public PriceQuote PriceQuote { get; private set; } = null!;

    public IReadOnlyList<ReviewItem> Reviews { get; private set; } = [];

    public IReadOnlyList<ProductQuestionItem> Questions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var product = await catalogQueries.GetProductAsync(slug, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        Product = product;
        PriceQuote = (await StorefrontPrices.QuoteAsync(catalogQueries, [product], cancellationToken))[product.Id];
        Reviews = await reviews.GetPublishedForProductAsync(product.Id, cancellationToken);
        Questions = await questions.GetForProductAsync(product.Id, cancellationToken);
        HttpContext.AddCacheTag($"product:{product.Slug.Value}");

        var snippet = SeoFormulas.Resolve(
            product.Seo,
            SeoFormulas.ProductTitle(product.Name, product.Seller.Name),
            SeoFormulas.ProductDescription(product.Name, product.ShortDescription, product.Seller.Name, PriceQuote.EffectivePriceKopecks),
            product.Name);
        ViewData["Title"] = snippet.Title;
        ViewData["Description"] = snippet.Description;
        H1 = snippet.H1;

        return Page();
    }

    public string H1 { get; private set; } = string.Empty;
}
