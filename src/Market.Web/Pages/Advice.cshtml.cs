using Market.Application;
using Market.Domain;
using Market.Web.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
[EnableRateLimiting("advice")]
public class AdviceModel(IAdviceService adviceService, ICatalogQueries catalogQueries) : PageModel
{
    private const int MaxQueryLength = 200;

    [BindProperty]
    public string? Q { get; set; }

    public string? Query { get; private set; }

    public Paged<Product> Products { get; private set; } = new([], 1, 1);

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = new Dictionary<int, PriceQuote>();

    public IActionResult OnGet() => RedirectToPage("/Search");

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var query = Q?.Trim();
        if (query is { Length: > MaxQueryLength })
        {
            query = query[..MaxQueryLength];
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return RedirectToPage("/Search");
        }

        var outcome = await adviceService.GetAdviceAsync(query, cancellationToken);
        if (outcome.FellBackToSearch)
        {
            return RedirectToPage("/Search", new { q = query, fromAdvice = true });
        }

        Query = query;
        Products = new Paged<Product>(outcome.Products, 1, 1);
        Prices = await StorefrontPrices.QuoteAsync(catalogQueries, outcome.Products, cancellationToken);
        return Page();
    }
}
