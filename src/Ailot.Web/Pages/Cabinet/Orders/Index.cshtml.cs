using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Orders;

public class IndexModel(ISellerOrderService sellerOrders) : PageModel
{
    public Paged<SellerOrderItem> Orders { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true)]
    public OrderStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Orders = await sellerOrders.ListAsync(CurrentUserId, Status, PageNumber, cancellationToken);
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
