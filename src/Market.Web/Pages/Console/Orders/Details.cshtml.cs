using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Orders;

[ConsolePermission(ConsolePermissions.OrdersView)]
public class DetailsModel(IOrderConsoleService orderConsole, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanEdit { get; private set; }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Tab { get; set; } = "main";

    public OrderConsoleDetails? Order { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersView, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        CanEdit = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersEdit, cancellationToken);

        Order = await orderConsole.GetAsync(Id, cancellationToken);
        return Order is null ? NotFound() : Page();
    }

    [ConsolePermission(ConsolePermissions.OrdersEdit)]
    public async Task<IActionResult> OnPostChangeStatusAsync(OrderStatus newStatus, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersEdit, cancellationToken))
        {
            return Forbid();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await orderConsole.ChangeStatusAsync(Id, newStatus, userId, actingUserName, cancellationToken);
        if (result.Outcome == OrderConsoleOperationOutcome.NotFound)
        {
            return NotFound();
        }

        HasAccess = true;
        CanEdit = true;
        Order = await orderConsole.GetAsync(Id, cancellationToken);
        if (Order is null)
        {
            return NotFound();
        }

        if (result.Outcome != OrderConsoleOperationOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return Page();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
