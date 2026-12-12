using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Registry of solution cards: the extended attributes (industry, stack, maturity, limitations) fill the
/// card and filter the registry. The operator edits the attributes of a solution on this screen; the
/// public card shows them in its passport block.
/// </summary>
public sealed class SolutionsModel(AilotDbContext db) : PageModel
{
    /// <summary>Solution card with the seller name.</summary>
    public sealed record Row(Product Product, string SellerName);

    /// <summary>Solutions after the filters.</summary>
    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>Distinct industries of the registry.</summary>
    public IReadOnlyList<string> Industries { get; private set; } = [];

    /// <summary>Distinct maturity values of the registry.</summary>
    public IReadOnlyList<string> Maturities { get; private set; } = [];

    /// <summary>Active industry filter.</summary>
    public string? Industry { get; private set; }

    /// <summary>Active maturity filter.</summary>
    public string? Maturity { get; private set; }

    /// <summary>Chosen solution for the attribute form.</summary>
    [BindProperty]
    public string SelectedProductId { get; set; } = string.Empty;

    /// <summary>Industry typed in the attribute form.</summary>
    [BindProperty]
    public string IndustryInput { get; set; } = string.Empty;

    /// <summary>Stack typed in the attribute form.</summary>
    [BindProperty]
    public string StackInput { get; set; } = string.Empty;

    /// <summary>Maturity typed in the attribute form.</summary>
    [BindProperty]
    public string MaturityInput { get; set; } = string.Empty;

    /// <summary>Limitations typed in the attribute form.</summary>
    [BindProperty]
    public string LimitationsInput { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(string? industry, string? maturity, CancellationToken cancellationToken)
    {
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry;
        Maturity = string.IsNullOrWhiteSpace(maturity) ? null : maturity;
        await LoadAsync(cancellationToken);
    }

    /// <summary>Saves the registry attributes of the chosen solution.</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(SelectedProductId, out var productId))
        {
            Error = "Выберите решение.";
        }
        else
        {
            var product = await db.Products.FirstOrDefaultAsync(item => item.Id == productId, cancellationToken);
            if (product is null)
            {
                Error = "Решение не найдено.";
            }
            else
            {
                try
                {
                    product.SetRegistryAttributes(IndustryInput, StackInput, MaturityInput, LimitationsInput);
                    await db.SaveChangesAsync(cancellationToken);
                    return RedirectToPage("/Test/Solutions");
                }
                catch (ArgumentException error)
                {
                    Error = error.Message;
                }
            }
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var query = db.Products.Where(product => product.IsActive);
        if (Industry is not null)
        {
            query = query.Where(product => product.Industry == Industry);
        }

        if (Maturity is not null)
        {
            query = query.Where(product => product.Maturity == Maturity);
        }

        var products = await query
            .OrderBy(product => product.Name)
            .Take(60)
            .Select(product => new { Product = product, SellerName = product.Seller.Name })
            .ToListAsync(cancellationToken);
        Rows = products
            .Select(item => new Row(item.Product, item.SellerName))
            .ToList();

        Industries = await db.Products
            .Where(product => product.IsActive && product.Industry != string.Empty)
            .Select(product => product.Industry)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);
        Maturities = await db.Products
            .Where(product => product.IsActive && product.Maturity != string.Empty)
            .Select(product => product.Maturity)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);
    }
}
