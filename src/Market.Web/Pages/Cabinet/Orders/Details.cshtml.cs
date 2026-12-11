using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Orders;

public class DetailsModel(ISellerOrderService sellerOrders) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public SellerOrderDetails? Order { get; private set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Order = await sellerOrders.GetAsync(CurrentUserId, Id, cancellationToken);
        return Order is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(OrderStatus newStatus, CancellationToken cancellationToken)
    {
        var result = await sellerOrders.ChangeStatusAsync(CurrentUserId, Id, newStatus, CurrentUserId, cancellationToken);
        if (result.Outcome == SellerOrderOperationOutcome.NotFound)
        {
            return NotFound();
        }

        Order = await sellerOrders.GetAsync(CurrentUserId, Id, cancellationToken);
        if (Order is null)
        {
            return NotFound();
        }

        if (result.Outcome != SellerOrderOperationOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return Page();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
