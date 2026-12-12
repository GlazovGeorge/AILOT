using System.Text.Json;
using Ailot.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Orders;

/// <summary>Карточка своей заявки — только для чтения, статусы ведёт исполнитель.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class DetailsModel(IBuyerOrderService buyerOrders) : CustomerCabinetPageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public BuyerOrderDetails? Order { get; private set; }

    /// <summary>
    /// Строки заказа с живым товаром в формате хранилища корзины браузера (<c>{p, v, q}</c>) —
    /// кнопка «Повторить заявку» кладёт их в <c>data-reorder-lines</c>, читает <c>cart.js</c>.
    /// </summary>
    public string ReorderLinesJson { get; private set; } = "[]";

    /// <summary>Число строк с удалённым с тех пор решением — в повтор не попадают.</summary>
    public int UnavailableLineCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Order = await buyerOrders.GetAsync(CurrentUserId, Id, cancellationToken);
        if (Order is null)
        {
            return NotFound();
        }

        var reorderLines = Order.Lines
            .Where(line => line.ProductId is not null)
            .Select(line => new ReorderLine(line.ProductId!.Value, line.VariantId, line.Quantity))
            .ToList();
        ReorderLinesJson = JsonSerializer.Serialize(reorderLines);
        UnavailableLineCount = Order.Lines.Count(line => line.ProductId is null);
        return Page();
    }

    /// <summary>Одна строка формата хранилища корзины браузера — имена полей однобуквенные намеренно, тем же контрактом, что <c>cart.js</c>.</summary>
    private sealed record ReorderLine(int p, int? v, int q);
}
