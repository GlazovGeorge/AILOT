using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Solutions;

/// <summary>
/// Паспорт решения — единый экран обо всём, что консоль знает о карточке: описание и характеристики,
/// разработчик, состояния публикации и модерации, состав, показатели и заявки. Действия модерации
/// (скрыть/вернуть, проверить/снять отметку) собраны здесь же; правка и удаление — отдельными
/// страницами под своими правами.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsView)]
public class DetailsModel(IProductConsoleAdminService productConsoleAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanEdit { get; private set; }

    public bool CanHide { get; private set; }

    public bool CanVerify { get; private set; }

    public bool CanDelete { get; private set; }

    public ProductConsoleAdminDetails? Product { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsView, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        await LoadPermissionsAsync(userId, cancellationToken);
        Product = await productConsoleAdmin.GetAsync(id, cancellationToken);
        return Product is null ? NotFound() : Page();
    }

    [ConsolePermission(ConsolePermissions.ProductsHide)]
    public async Task<IActionResult> OnPostHideAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (!await EnsureAsync(ConsolePermissions.ProductsHide, cancellationToken))
        {
            return Forbid();
        }

        var result = await productConsoleAdmin.HideAsync(
            id, reason ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        await ApplyResultAsync(result, "Решение скрыто с витрины.", cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.ProductsHide)]
    public async Task<IActionResult> OnPostUnhideAsync(int id, CancellationToken cancellationToken)
    {
        if (!await EnsureAsync(ConsolePermissions.ProductsHide, cancellationToken))
        {
            return Forbid();
        }

        var result = await productConsoleAdmin.UnhideAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        await ApplyResultAsync(result, "Решение возвращено на витрину.", cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.ProductsVerify)]
    public async Task<IActionResult> OnPostVerifyAsync(int id, CancellationToken cancellationToken)
    {
        if (!await EnsureAsync(ConsolePermissions.ProductsVerify, cancellationToken))
        {
            return Forbid();
        }

        var result = await productConsoleAdmin.VerifyAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        await ApplyResultAsync(result, "Отметка «Проверено площадкой» поставлена.", cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.ProductsVerify)]
    public async Task<IActionResult> OnPostUnverifyAsync(int id, CancellationToken cancellationToken)
    {
        if (!await EnsureAsync(ConsolePermissions.ProductsVerify, cancellationToken))
        {
            return Forbid();
        }

        var result = await productConsoleAdmin.UnverifyAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        await ApplyResultAsync(result, "Отметка «Проверено площадкой» снята.", cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    private async Task LoadPermissionsAsync(string userId, CancellationToken cancellationToken)
    {
        CanEdit = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsEdit, cancellationToken);
        CanHide = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsHide, cancellationToken);
        CanVerify = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsVerify, cancellationToken);
        CanDelete = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsDelete, cancellationToken);
    }

    private async Task ApplyResultAsync(
        ProductConsoleAdminResult result, string successMessage, CancellationToken cancellationToken)
    {
        if (result.Outcome == ProductConsoleAdminOutcome.Success)
        {
            SuccessMessage = successMessage;
            return;
        }

        ErrorMessage = result.Outcome == ProductConsoleAdminOutcome.NotFound
            ? "Решение не найдено."
            : string.Join(" ", result.Errors);
    }

    private async Task<bool> EnsureAsync(string permissionKey, CancellationToken cancellationToken) =>
        await consoleAccess.HasAsync(CurrentUserId, permissionKey, cancellationToken);

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
