using System.Security.Claims;
using Market.Application;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet;

public class IndexModel(ISellerOrderService sellerOrders, ISellerDashboardQueries dashboardQueries) : PageModel
{
    public int NewOrderCount { get; private set; }

    public SellerDashboard Dashboard { get; private set; } =
        new(NewOrders: 0, AcceptedOrders: 0, ActiveProducts: 0, HiddenByOwnerProducts: 0, PendingReviews: 0, ProductsWithoutPhoto: 0);

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        NewOrderCount = await sellerOrders.GetNewOrderCountAsync(CurrentUserId, cancellationToken);
        Dashboard = await dashboardQueries.GetAsync(CurrentUserId, cancellationToken) ?? Dashboard;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
