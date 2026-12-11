using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Banners;

[ConsolePermission(ConsolePermissions.PromoEdit)]
public class IndexModel(IBannerAdminService bannerAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<BannerAdminItem> Rows { get; private set; } = [];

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

        Rows = await bannerAdmin.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostActivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await bannerAdmin.ActivateAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await bannerAdmin.DeactivateAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int id, CancellationToken cancellationToken)
    {
        var result = await bannerAdmin.MoveUpAsync(id, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int id, CancellationToken cancellationToken)
    {
        var result = await bannerAdmin.MoveDownAsync(id, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(BannerOperationResult result)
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
