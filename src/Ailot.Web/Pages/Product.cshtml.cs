using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Caching;
using Ailot.Web.Catalog;
using Ailot.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages;

[OutputCache(PolicyName = "Product")]
[EnableRateLimiting("dynamic")]
public class ProductModel(
    ICatalogQueries catalogQueries,
    IReviewService reviews,
    IProductQuestionService questions,
    IProductRequirementQueries requirementQueries,
    AilotDbContext db) : PageModel
{
    public Product Product { get; private set; } = null!;

    public PriceQuote PriceQuote { get; private set; } = null!;

    public IReadOnlyList<ReviewItem> Reviews { get; private set; } = [];

    public IReadOnlyList<ProductQuestionItem> Questions { get; private set; } = [];

    /// <summary>Requirements and recommendations shown to the customer.</summary>
    public IReadOnlyList<SolutionRequirementItem> Requirements { get; private set; } = [];

    /// <summary>Compliance requirements of the solution with the checked status.</summary>
    public IReadOnlyList<(string Code, string Title, ComplianceStatus Status)> Compliance { get; private set; } = [];

    /// <summary>Implementation partners linked to the solution.</summary>
    public IReadOnlyList<(string Name, decimal Rating, string Region, string Responsibility)> Integrators { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var product = await catalogQueries.GetProductAsync(slug, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        Requirements = await requirementQueries.GetForProductAsync(product.Id, cancellationToken);

        var complianceRows = await db.ProductCompliances
            .Where(link => link.ProductId == product.Id)
            .Join(
                db.ComplianceRequirements,
                link => link.RequirementId,
                requirement => requirement.Id,
                (link, requirement) => new { requirement.Code, requirement.Title, link.Status })
            .ToListAsync(cancellationToken);
        Compliance = complianceRows
            .Select(row => (row.Code, row.Title, row.Status))
            .ToList();
        var integratorRows = await db.IntegratorProducts
            .Where(link => link.ProductId == product.Id)
            .Join(
                db.Integrators,
                link => link.IntegratorId,
                integrator => integrator.Id,
                (link, integrator) => new { integrator.Name, integrator.Rating, integrator.Region, integrator.Responsibility })
            .ToListAsync(cancellationToken);
        Integrators = integratorRows
            .Select(row => (row.Name, row.Rating, row.Region, row.Responsibility))
            .ToList();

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
