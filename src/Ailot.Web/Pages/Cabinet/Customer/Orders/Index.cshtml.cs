using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Orders;

/// <summary>Заявки покупателя: только свои, фильтр по статусу, страницы.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(IBuyerOrderService buyerOrders) : CustomerCabinetPageModel
{
    public Paged<BuyerOrderItem> Orders { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true, Name = "status")]
    public OrderStatus? Status { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Orders = await buyerOrders.ListAsync(CurrentUserId, Math.Max(1, PageNumber), cancellationToken);

        // Фильтр по статусу применяется на стороне страницы: контракт IBuyerOrderService отдаёт
        // полную страницу, а серверная фильтрация истории заказов покупателя не заведена.
        if (Status is { } status)
        {
            Orders = new Paged<BuyerOrderItem>(
                Orders.Items.Where(order => order.Status == status).ToList(),
                Orders.Page,
                Orders.TotalPages);
        }
    }
}
