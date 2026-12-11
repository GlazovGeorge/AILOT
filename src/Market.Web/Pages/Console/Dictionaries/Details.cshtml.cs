using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Dictionaries;

[ConsolePermission(ConsolePermissions.DictionariesEdit)]
public class DetailsModel(IDictionaryAdminService dictionaryAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? EditId { get; set; }

    [BindProperty]
    public string? NewValue { get; set; }

    [BindProperty]
    public string? RenameValue { get; set; }

    public DictionaryDetails? Dictionary { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.DictionariesEdit, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        Dictionary = await dictionaryAdmin.GetAsync(Id, cancellationToken);
        if (Dictionary is null)
        {
            return NotFound();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.AddValueAsync(
            Id, NewValue ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostRenameAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.RenameValueAsync(
            Id, valueId, RenameValue ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostActivateAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.ActivateValueAsync(Id, valueId, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.DeactivateValueAsync(Id, valueId, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.MoveValueUpAsync(Id, valueId, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.MoveValueDownAsync(Id, valueId, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int valueId, CancellationToken cancellationToken)
    {
        var result = await dictionaryAdmin.DeleteValueAsync(Id, valueId, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(DictionaryOperationResult result)
    {
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Details", new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
