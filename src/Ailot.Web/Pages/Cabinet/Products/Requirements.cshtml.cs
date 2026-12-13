using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Products;

/// <summary>
/// The requirements step of the solution card: hard prerequisites ("нужна CRM Битрикс24") and
/// recommendations ("для колл-центров от 10 операторов"). Rows persist immediately — no drafts.
/// </summary>
public class RequirementsModel(
    IProductAdminService productAdmin,
    IProductRequirementQueries queries,
    IProductRequirementsService service) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public string ProductName { get; private set; } = string.Empty;

    public IReadOnlyList<SolutionRequirementItem> Rows { get; private set; } = [];

    [BindProperty]
    public string Kind { get; set; } = nameof(SolutionRequirementKind.Requirement);

    [BindProperty]
    public string Text { get; set; } = string.Empty;

    [BindProperty]
    public int RemoveIndex { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadAsync(product.Name, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var rows = await CurrentDraftsAsync(cancellationToken);
        var kind = Kind == nameof(SolutionRequirementKind.Recommendation)
            ? SolutionRequirementKind.Recommendation
            : SolutionRequirementKind.Requirement;
        rows.Add(new SolutionRequirementDraft(kind, Text));
        return await SaveAsync(rows, product.Name, cancellationToken);
    }

    public async Task<IActionResult> OnPostRemoveAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        var rows = await CurrentDraftsAsync(cancellationToken);
        if (RemoveIndex >= 0 && RemoveIndex < rows.Count)
        {
            rows.RemoveAt(RemoveIndex);
        }

        return await SaveAsync(rows, product.Name, cancellationToken);
    }

    private async Task<List<SolutionRequirementDraft>> CurrentDraftsAsync(CancellationToken cancellationToken)
    {
        var rows = await queries.GetForProductAsync(Id, cancellationToken);
        return rows.Select(row => new SolutionRequirementDraft(row.Kind, row.Text)).ToList();
    }

    private async Task<IActionResult> SaveAsync(
        IReadOnlyList<SolutionRequirementDraft> rows, string productName, CancellationToken cancellationToken)
    {
        try
        {
            await service.SetRequirementsAsync(Id, rows, cancellationToken);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            await LoadAsync(productName, cancellationToken);
            ModelState.AddModelError(string.Empty, exception.Message);
            return Page();
        }

        return RedirectToPage("Requirements", new { id = Id });
    }

    private async Task LoadAsync(string productName, CancellationToken cancellationToken)
    {
        ProductName = productName;
        Rows = await queries.GetForProductAsync(Id, cancellationToken);
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
