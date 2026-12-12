using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Library of compliance requirements: the norms of 152-ФЗ and industry regulators, the solutions linked
/// to them and the checked status. The links are visible on the solution page and in the matrix here.
/// </summary>
public sealed class ComplianceModel(AilotDbContext db) : PageModel
{
    /// <summary>Requirements of the library.</summary>
    public IReadOnlyList<ComplianceRequirement> Requirements { get; private set; } = [];

    /// <summary>Solutions with their compliance links.</summary>
    public IReadOnlyList<SolutionRow> Solutions { get; private set; } = [];

    /// <summary>Number of compliant links.</summary>
    public int CompliantCount { get; private set; }

    /// <summary>Number of partial links.</summary>
    public int PartialCount { get; private set; }

    /// <summary>Number of non-compliant links.</summary>
    public int NotCompliantCount { get; private set; }

    /// <summary>Solution of the status form.</summary>
    [BindProperty]
    public string SelectedProductId { get; set; } = string.Empty;

    /// <summary>Requirement of the status form.</summary>
    [BindProperty]
    public string SelectedRequirementId { get; set; } = string.Empty;

    /// <summary>Status chosen in the form.</summary>
    [BindProperty]
    public string SelectedStatus { get; set; } = nameof(ComplianceStatus.Compliant);

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Solution row of the matrix.</summary>
    public sealed record SolutionRow(Product Product, IReadOnlyDictionary<Guid, ComplianceStatus> Statuses);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Records the compliance status of the solution against the requirement.</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(SelectedProductId, out var productId)
            || !Guid.TryParse(SelectedRequirementId, out var requirementId)
            || !Enum.TryParse<ComplianceStatus>(SelectedStatus, ignoreCase: true, out var status))
        {
            Error = "Выберите решение, требование и статус.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var link = await db.ProductCompliances
            .FirstOrDefaultAsync(item => item.ProductId == productId && item.RequirementId == requirementId, cancellationToken);
        if (link is null)
        {
            link = new ProductCompliance(productId, requirementId, DateTime.UtcNow);
            db.ProductCompliances.Add(link);
        }

        link.SetStatus(status, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Compliance");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Requirements = await db.ComplianceRequirements
            .OrderBy(requirement => requirement.Regulator)
            .ThenBy(requirement => requirement.Code)
            .ToListAsync(cancellationToken);

        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .Take(15)
            .ToListAsync(cancellationToken);
        var ids = products.Select(product => product.Id).ToList();
        var links = await db.ProductCompliances
            .Where(link => ids.Contains(link.ProductId))
            .ToListAsync(cancellationToken);
        Solutions = products
            .Select(product => new SolutionRow(
                product,
                links.Where(link => link.ProductId == product.Id).ToDictionary(link => link.RequirementId, link => link.Status)))
            .ToList();

        CompliantCount = links.Count(link => link.Status == ComplianceStatus.Compliant);
        PartialCount = links.Count(link => link.Status == ComplianceStatus.Partial);
        NotCompliantCount = links.Count(link => link.Status == ComplianceStatus.NotCompliant);
    }
}
