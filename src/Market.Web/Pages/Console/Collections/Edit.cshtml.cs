using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Collections;

[ConsolePermission(ConsolePermissions.PromoEdit)]
public class EditModel(ICollectionAdminService collectionAdmin, IProductConsoleService productConsole) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty]
    public string? Name { get; set; }

    public CollectionDetails? Collection { get; private set; }

    public IReadOnlyList<ProductConsoleItem> SearchResults { get; private set; } = [];

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Collection = await collectionAdmin.GetAsync(Id, cancellationToken);
        if (Collection is null)
        {
            return NotFound();
        }

        Name = Collection.Name;

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var filter = new ProductConsoleFilter(Search, null, null, null, null);
            var page = await productConsole.ListAsync(filter, "name", "asc", 1, 20, cancellationToken);
            SearchResults = page.Items;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostRenameAsync(CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.RenameAsync(Id, Name ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostActivateAsync(CancellationToken cancellationToken)
    {
        await collectionAdmin.ActivateAsync(Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken)
    {
        await collectionAdmin.DeactivateAsync(Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostAddProductAsync(int productId, CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.AddProductAsync(Id, productId, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id, search = Search });
    }

    public async Task<IActionResult> OnPostRemoveProductAsync(int collectionProductId, CancellationToken cancellationToken)
    {
        await collectionAdmin.RemoveProductAsync(Id, collectionProductId, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostMoveProductUpAsync(int collectionProductId, CancellationToken cancellationToken)
    {
        await collectionAdmin.MoveProductUpAsync(Id, collectionProductId, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostMoveProductDownAsync(int collectionProductId, CancellationToken cancellationToken)
    {
        await collectionAdmin.MoveProductDownAsync(Id, collectionProductId, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
