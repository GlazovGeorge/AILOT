using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Industry solution packages: the set of solutions of one industry with the agreed KPI and the typical
/// pilot plan. The package is assembled from the catalog by the industry attribute of the cards and
/// starts a standard pilot with one click.
/// </summary>
public sealed class PackagesModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Industry package from the platform settings.</summary>
    public sealed record Package(
        string Code,
        string Industry,
        string Title,
        string Description,
        string Kpi,
        string PilotPlan,
        IReadOnlyList<string> Solutions);

    /// <summary>Packages assembled from the settings and the catalog.</summary>
    public IReadOnlyList<Package> Packages { get; private set; } = [];

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Starts the typical pilot of the package: a draft pilot with the package KPI and playbook.</summary>
    public async Task<IActionResult> OnPostStartAsync(string code, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var package = Packages.FirstOrDefault(item => item.Code == code);
        if (package is null)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var sellerUserId = await db.Products
            .Where(product => product.Industry == package.Industry && product.IsActive)
            .OrderBy(product => product.Id)
            .Select(product => product.Seller.UserId)
            .FirstOrDefaultAsync(cancellationToken);
        var executorUserId = sellerUserId ?? await db.Users.Select(user => user.Id).FirstOrDefaultAsync(cancellationToken);
        if (executorUserId is null)
        {
            Error = "Нет исполнителя для пилота: заведите аккаунт исполнителя.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var now = DateTime.UtcNow;
        var pilot = new Pilot($"Пилот: {package.Title}", package.Kpi, executorUserId, now);
        pilot.ApplyPlaybook("pilot-3-weeks", now);
        db.Pilots.Add(pilot);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage("/Test/Pilot", new { pilotId = pilot.Id });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var definitions = configuration.GetSection("Platform:IndustryPackages").GetChildren()
            .Select(section => new
            {
                Code = section["Code"] ?? string.Empty,
                Industry = section["Industry"] ?? string.Empty,
                Title = section["Title"] ?? string.Empty,
                Description = section["Description"] ?? string.Empty,
                Kpi = section["Kpi"] ?? string.Empty,
                PilotPlan = section["PilotPlan"] ?? string.Empty,
            })
            .Where(item => item.Code.Length > 0 && item.Industry.Length > 0 && item.Title.Length > 0)
            .ToList();

        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .Select(product => new { product.Name, product.Industry })
            .ToListAsync(cancellationToken);

        Packages = definitions
            .Select(item => new Package(
                item.Code,
                item.Industry,
                item.Title,
                item.Description,
                item.Kpi,
                item.PilotPlan,
                products.Where(product => product.Industry == item.Industry).Select(product => product.Name).Take(6).ToList()))
            .ToList();
    }
}
