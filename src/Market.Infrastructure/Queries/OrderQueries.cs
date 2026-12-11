using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <inheritdoc cref="IOrderQueries"/>
internal sealed class OrderQueries(MarketDbContext db) : IOrderQueries
{
    public async Task<IReadOnlyList<Order>> ByCheckoutAsync(Guid reference, CancellationToken cancellationToken) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.CheckoutReference == reference)
            .Include(o => o.Lines)
            .OrderBy(o => o.Id)
            .ToListAsync(cancellationToken);

    public async Task<Paged<Order>> ForSellerAsync(
        int sellerId, OrderStatus? status, int pageNumber, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking()
            .Where(o => o.SellerId == sellerId)
            .Where(o => status == null || o.Status == status)
            .Include(o => o.Lines)
            .OrderByDescending(o => o.CreatedAtUtc);

        return await Paging.ToPagedAsync(query, pageNumber, cancellationToken);
    }

    public async Task<Order?> ForSellerByIdAsync(int sellerId, int orderId, CancellationToken cancellationToken) =>
        await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.SellerId == sellerId && o.Id == orderId, cancellationToken);

    public async Task<Paged<Order>> ForCustomerAsync(int customerId, int pageNumber, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .Include(o => o.Lines)
            .OrderByDescending(o => o.CreatedAtUtc);

        return await Paging.ToPagedAsync(query, pageNumber, cancellationToken);
    }

    public async Task<Order?> ForCustomerByIdAsync(int customerId, int orderId, CancellationToken cancellationToken) =>
        await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.CustomerId == customerId && o.Id == orderId, cancellationToken);
}
