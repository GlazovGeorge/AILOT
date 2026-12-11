using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Sellers;

[ConsolePermission(ConsolePermissions.SellersView)]
public class DetailsModel(ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public SellerConsoleDetails? Seller { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.SellersView, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        Seller = await sellerAdmin.GetDetailsAsync(id, cancellationToken);
        if (Seller is null)
        {
            return NotFound();
        }

        return Page();
    }
}
