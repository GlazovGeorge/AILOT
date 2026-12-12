using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Catalog of the implementation partners: the integrators with the rating and the responsibility zone,
/// linked to the solution cards of the platform.
/// </summary>
public sealed class IntegratorsModel(AilotDbContext db) : PageModel
{
    /// <summary>Integrators with the linked solutions.</summary>
    public IReadOnlyList<IntegratorRow> Integrators { get; private set; } = [];

    /// <summary>Solutions available for the link.</summary>
    public IReadOnlyList<Product> Products { get; private set; } = [];

    /// <summary>Chosen integrator of the form.</summary>
    [BindProperty]
    public string SelectedIntegratorId { get; set; } = string.Empty;

    /// <summary>Chosen solution of the form.</summary>
    [BindProperty]
    public string SelectedProductId { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Integrator with the linked solutions.</summary>
    public sealed record IntegratorRow(Integrator Integrator, IReadOnlyList<Product> Products);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Links the integrator to the solution card.</summary>
    public async Task<IActionResult> OnPostLinkAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedIntegratorId, out var integratorId) || !int.TryParse(SelectedProductId, out var productId))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите интегратора и решение.";
            return Page();
        }

        var exists = await db.IntegratorProducts.AnyAsync(
            link => link.IntegratorId == integratorId && link.ProductId == productId,
            cancellationToken);
        if (!exists)
        {
            db.IntegratorProducts.Add(new IntegratorProduct(integratorId, productId, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Интегратор привязан к карточке решения.";
        }
        else
        {
            Message = "Эта связь уже существует.";
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var integrators = await db.Integrators
            .OrderByDescending(integrator => integrator.Rating)
            .ToListAsync(cancellationToken);
        var links = await db.IntegratorProducts.ToListAsync(cancellationToken);
        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.Name)
            .ToListAsync(cancellationToken);
        Products = products;
        Integrators = integrators
            .Select(integrator => new IntegratorRow(
                integrator,
                links
                    .Where(link => link.IntegratorId == integrator.Id)
                    .Select(link => products.FirstOrDefault(product => product.Id == link.ProductId))
                    .Where(product => product is not null)
                    .Select(product => product!)
                    .ToList()))
            .ToList();
    }
}
