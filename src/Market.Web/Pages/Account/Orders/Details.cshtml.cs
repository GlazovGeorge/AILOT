using System.Security.Claims;
using System.Text.Json;
using Market.Application;
using Market.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Account.Orders;

/// <summary>Карточка своего заказа — только для чтения, статусы ведёт продавец (правило платформы).</summary>
[Authorize]
public sealed class DetailsModel(IBuyerOrderService buyerOrders) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    public BuyerOrderDetails? Order { get; private set; }

    /// <summary>
    /// Строки заказа с известным товаром, в формате хранилища корзины браузера (<c>{p, v, q}</c>) —
    /// кнопка «Повторить заказ» кладёт это в <c>data-reorder-lines</c>, читает <c>cart.js</c>.
    /// Пусто, если ни одна строка не сохранила товар.
    /// </summary>
    public string ReorderLinesJson { get; private set; } = "[]";

    /// <summary>Число строк заказа с удалённым с тех пор товаром — не попадают в повтор.</summary>
    public int UnavailableLineCount { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (RedirectIfWrongRole() is { } redirect)
        {
            return redirect;
        }

        Order = await buyerOrders.GetAsync(CurrentUserId, Id, cancellationToken);
        if (Order is null)
        {
            return NotFound();
        }

        var reorderLines = Order.Lines
            .Where(l => l.ProductId is not null)
            .Select(l => new ReorderLine(l.ProductId!.Value, l.VariantId, l.Quantity))
            .ToList();
        ReorderLinesJson = JsonSerializer.Serialize(reorderLines);
        UnavailableLineCount = Order.Lines.Count(l => l.ProductId is null);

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

    /// <summary>Одна строка формата хранилища корзины браузера — имена полей однобуквенные намеренно, тем же контрактом, что <c>cart.js</c>.</summary>
    private sealed record ReorderLine(int p, int? v, int q);
}
