using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Orders;

/// <inheritdoc cref="ISellerOrderService"/>
internal sealed class SellerOrderService(MarketDbContext db, IOrderQueries orderQueries) : ISellerOrderService
{
    public async Task<Paged<SellerOrderItem>> ListAsync(
        string sellerUserId, OrderStatus? status, int page, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return new Paged<SellerOrderItem>([], 1, 1);
        }

        var orders = await orderQueries.ForSellerAsync(sellerId.Value, status, page, cancellationToken);
        var items = orders.Items
            .Select(o => new SellerOrderItem(
                o.Id, o.Number, o.CreatedAtUtc, o.Contact.Name, o.Lines.Count, o.TotalKopecks, o.Status))
            .ToList();

        return new Paged<SellerOrderItem>(items, orders.Page, orders.TotalPages);
    }

    public async Task<SellerOrderDetails?> GetAsync(string sellerUserId, int orderId, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        var order = await orderQueries.ForSellerByIdAsync(sellerId.Value, orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        var lines = order.Lines
            .Select(l => new SellerOrderLine(
                l.ProductName, l.VariantName, l.Sku, l.UnitPriceKopecks, l.Quantity, l.TotalKopecks,
                l.ListPriceKopecks, l.DiscountKopecks))
            .ToList();

        return new SellerOrderDetails(
            order.Id, order.Number, order.CreatedAtUtc, order.Status, order.AllowedNextStatuses,
            order.Contact.Name, order.Contact.Phone, order.Contact.Email, order.Contact.Comment,
            lines, order.TotalKopecks, order.PromoCode, order.PromoDiscountKopecks);
    }

    public async Task<SellerOrderOperationResult> ChangeStatusAsync(
        string sellerUserId, int orderId, OrderStatus newStatus, string? changedByUserId,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return SellerOrderOperationResult.NotFound();
        }

        var order = await db.Orders.FirstOrDefaultAsync(
            o => o.Id == orderId && o.SellerId == sellerId, cancellationToken);
        if (order is null)
        {
            return SellerOrderOperationResult.NotFound();
        }

        try
        {
            order.ChangeStatus(newStatus, changedByUserId);
        }
        catch (InvalidOperationException ex)
        {
            return SellerOrderOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        return SellerOrderOperationResult.Success();
    }

    public async Task<int> GetNewOrderCountAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        return sellerId is null
            ? 0
            : await db.Orders.AsNoTracking().CountAsync(
                o => o.SellerId == sellerId && o.Status == OrderStatus.New, cancellationToken);
    }

    private async Task<int?> ResolveSellerIdAsync(string sellerUserId, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
