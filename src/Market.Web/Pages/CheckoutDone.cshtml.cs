using Market.Application;
using Market.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages;

/// <summary>
/// «Заказ принят» — номера всех заказов одного оформления, продавец, сумма и условия оплаты
/// и доставки каждого продавца. Ссылка живёт постоянно: единственный способ покупателя вернуться
/// к номерам заказов, кроме письма. Персональных данных не показывает — только то, что и так
/// публично известно продавцу.
/// </summary>
[AllowAnonymous]
public sealed class CheckoutDoneModel(IOrderQueries orderQueries, ISellerQueries sellerQueries) : PageModel
{
    public IReadOnlyList<CheckoutDoneOrder> Orders { get; private set; } = [];

    /// <summary>Вошедший покупатель — показывает ссылку «Мои заказы» на историю (истории самой сдана).</summary>
    public bool IsBuyer => User.Identity?.IsAuthenticated == true && User.IsInRole(IdentityRoles.Buyer);

    public async Task OnGetAsync(Guid reference, CancellationToken cancellationToken)
    {
        var orders = await orderQueries.ByCheckoutAsync(reference, cancellationToken);
        if (orders.Count == 0)
        {
            // Тот же ответ и для честного оформления, отклонённого honeypot'ом (нет в БД по
            // построению), и для битой/устаревшей ссылки — различать эти случаи странице незачем.
            return;
        }

        var sellerIds = orders.Select(o => o.SellerId).Distinct().ToList();
        var sellers = await sellerQueries.GetByIdsAsync(sellerIds, cancellationToken);

        Orders = orders
            .Select(o =>
            {
                sellers.TryGetValue(o.SellerId, out var seller);
                return new CheckoutDoneOrder(
                    o.Number,
                    seller?.Name ?? "Продавец",
                    o.TotalKopecks,
                    seller?.PaymentTerms ?? string.Empty,
                    seller?.DeliveryTerms ?? string.Empty);
            })
            .ToList();
    }
}

/// <summary>Одна строка страницы «заказ принят» — без контактов покупателя, только номер и условия продавца.</summary>
public sealed record CheckoutDoneOrder(
    string Number, string SellerName, long TotalKopecks, string PaymentTerms, string DeliveryTerms);
