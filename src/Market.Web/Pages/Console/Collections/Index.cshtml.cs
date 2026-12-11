using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Collections;

[ConsolePermission(ConsolePermissions.PromoEdit)]
public class IndexModel(ICollectionAdminService collectionAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<CollectionAdminItem> Rows { get; private set; } = [];

    [BindProperty]
    public string? NewName { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.PromoEdit, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Rows = await collectionAdmin.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.CreateAsync(NewName ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage("./Index");
        }

        return RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    public async Task<IActionResult> OnPostActivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.ActivateAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.DeactivateAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int id, CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.MoveUpAsync(id, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int id, CancellationToken cancellationToken)
    {
        var result = await collectionAdmin.MoveDownAsync(id, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(CollectionOperationResult result)
    {
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
