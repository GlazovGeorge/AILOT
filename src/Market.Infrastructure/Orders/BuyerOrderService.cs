using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Orders;

/// <inheritdoc cref="IBuyerOrderService"/>
internal sealed class BuyerOrderService(MarketDbContext db, IOrderQueries orderQueries, ISellerQueries sellerQueries)
    : IBuyerOrderService
{
    public async Task<Paged<BuyerOrderItem>> ListAsync(string userId, int page, CancellationToken cancellationToken)
    {
        var customerId = await ResolveCustomerIdAsync(userId, cancellationToken);
        if (customerId is null)
        {
            return new Paged<BuyerOrderItem>([], 1, 1);
        }

        var orders = await orderQueries.ForCustomerAsync(customerId.Value, page, cancellationToken);
        var sellerIds = orders.Items.Select(o => o.SellerId).Distinct().ToList();
        var sellers = await sellerQueries.GetByIdsAsync(sellerIds, cancellationToken);
        var positions = await CheckoutPositionsAsync(orders.Items.Select(o => o.CheckoutReference), cancellationToken);

        var items = orders.Items
            .Select(o =>
            {
                sellers.TryGetValue(o.SellerId, out var seller);
                var (position, total) = positions[o.Id];
                return new BuyerOrderItem(
                    o.Id, o.Number, o.CreatedAtUtc, seller?.Name ?? "Продавец", o.Lines.Count, o.TotalKopecks,
                    o.Status, o.CheckoutReference, position, total);
            })
            .ToList();

        return new Paged<BuyerOrderItem>(items, orders.Page, orders.TotalPages);
    }

    public async Task<BuyerOrderDetails?> GetAsync(string userId, int orderId, CancellationToken cancellationToken)
    {
        var customerId = await ResolveCustomerIdAsync(userId, cancellationToken);
        if (customerId is null)
        {
            return null;
        }

        var order = await orderQueries.ForCustomerByIdAsync(customerId.Value, orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var sellers = await sellerQueries.GetByIdsAsync([order.SellerId], cancellationToken);
        sellers.TryGetValue(order.SellerId, out var seller);

        var lines = order.Lines
            .Select(l => new BuyerOrderLine(
                l.ProductName, l.VariantName, l.Sku, l.UnitPriceKopecks, l.Quantity, l.TotalKopecks,
                l.ProductId, l.ProductVariantId, l.ListPriceKopecks, l.DiscountKopecks))
            .ToList();

        var history = order.StatusHistory
            .OrderBy(h => h.CreatedAtUtc)
            .Select(h => new BuyerOrderStatusEntry(h.FromStatus, h.ToStatus, h.CreatedAtUtc))
            .ToList();

        return new BuyerOrderDetails(
            order.Id, order.Number, order.CreatedAtUtc, order.Status, lines, order.TotalKopecks,
            order.SellerId, seller?.Name ?? "Продавец", seller?.Slug.Value ?? string.Empty,
            seller?.PaymentTerms ?? string.Empty, seller?.DeliveryTerms ?? string.Empty,
            order.CheckoutReference, history, order.PromoCode, order.PromoDiscountKopecks);
    }

    private async Task<int?> ResolveCustomerIdAsync(string userId, CancellationToken cancellationToken) =>
        await db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Позиция и общее число заказов внутри каждого их оформления («1 из 2») — считается по всем
    /// заказам оформления, не только по показанным на текущей странице, иначе счётчик был бы
    /// верен только пока оба заказа одного оформления попадают на одну и ту же страницу. Все
    /// заказы одного оформления принадлежат одному покупателю по построению (оформление —
    /// действие одного вошедшего или одного гостя) — второй запрос не проверяет владельца заново.
    /// </summary>
    private async Task<IReadOnlyDictionary<int, (int Position, int Total)>> CheckoutPositionsAsync(
        IEnumerable<Guid> checkoutReferences, CancellationToken cancellationToken)
    {
        var distinctReferences = checkoutReferences.Distinct().ToList();
        var result = new Dictionary<int, (int Position, int Total)>();
        if (distinctReferences.Count == 0)
        {
            return result;
        }

        var siblingIds = await db.Orders.AsNoTracking()
            .Where(o => distinctReferences.Contains(o.CheckoutReference))
            .Select(o => new { o.CheckoutReference, o.Id })
            .ToListAsync(cancellationToken);

        foreach (var group in siblingIds.GroupBy(x => x.CheckoutReference))
        {
            var ordered = group.OrderBy(x => x.Id).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                result[ordered[i].Id] = (i + 1, ordered.Count);
            }
        }

        return result;
    }
}
