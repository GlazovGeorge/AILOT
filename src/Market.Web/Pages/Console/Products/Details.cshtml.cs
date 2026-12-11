using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Products;

[ConsolePermission(ConsolePermissions.ProductsView)]
public class DetailsModel(IProductConsoleService productConsole, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanHide { get; private set; }

    public bool CanVerify { get; private set; }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    // Nullable — эта форма не единственная на странице (есть ещё форма "Вернуть на витрину"
    // без поля причины); non-nullable string без [Required] всё равно подразумеваемо обязателен
    // в ASP.NET Core MVC и провалил бы отправку ЛЮБОЙ формы страницы, где поля Reason нет.
    [BindProperty]
    public string? Reason { get; set; }

    public ProductConsoleDetails? Product { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsView, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        CanHide = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsHide, cancellationToken);
        CanVerify = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsVerify, cancellationToken);
        Product = await productConsole.GetAsync(Id, cancellationToken);
        return Product is null ? NotFound() : Page();
    }

    [ConsolePermission(ConsolePermissions.ProductsHide)]
    public async Task<IActionResult> OnPostHideAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsHide, cancellationToken))
        {
            return Forbid();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await productConsole.HideAsync(Id, Reason ?? string.Empty, userId, actingUserName, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.ProductsHide)]
    public async Task<IActionResult> OnPostUnhideAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsHide, cancellationToken))
        {
            return Forbid();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await productConsole.UnhideAsync(Id, userId, actingUserName, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.ProductsVerify)]
    public async Task<IActionResult> OnPostVerifyAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsVerify, cancellationToken))
        {
            return Forbid();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await productConsole.VerifyAsync(Id, userId, actingUserName, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.ProductsVerify)]
    public async Task<IActionResult> OnPostUnverifyAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsVerify, cancellationToken))
        {
            return Forbid();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await productConsole.UnverifyAsync(Id, userId, actingUserName, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    private async Task<IActionResult> ApplyResultAsync(ProductConsoleOperationResult result, CancellationToken cancellationToken)
    {
        if (result.Outcome == ProductConsoleOperationOutcome.NotFound)
        {
            return NotFound();
        }

        HasAccess = true;
        CanHide = true;
        CanVerify = true;
        Product = await productConsole.GetAsync(Id, cancellationToken);
        if (Product is null)
        {
            return NotFound();
        }

        if (result.Outcome != ProductConsoleOperationOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return Page();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
