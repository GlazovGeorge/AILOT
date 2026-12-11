using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Account.Orders;

/// <summary>
/// История заказов покупателя — своё и только своё; продавец и владелец сюда не привязаны,
/// их роль отправляет в свою область (тот же приём, что <see cref="IndexModel"/> профиля).
/// </summary>
[Authorize]
public sealed class IndexModel(IBuyerOrderService buyerOrders) : PageModel
{
    public Paged<BuyerOrderItem> Orders { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (RedirectIfWrongRole() is { } redirect)
        {
            return redirect;
        }

        Orders = await buyerOrders.ListAsync(CurrentUserId, PageNumber, cancellationToken);
        return Page();
    }

    private IActionResult? RedirectIfWrongRole()
    {
        if (User.IsInRole(IdentityRoles.Seller))
        {
            return LocalRedirect("/cabinet");
        }

        if (User.IsInRole(IdentityRoles.Owner))
        {
            return LocalRedirect("/console");
        }

        return null;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
