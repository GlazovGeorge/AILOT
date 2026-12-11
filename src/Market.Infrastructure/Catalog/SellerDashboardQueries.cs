using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="ISellerDashboardQueries"/>
internal sealed class SellerDashboardQueries(MarketDbContext db) : ISellerDashboardQueries
{
    public async Task<SellerDashboard?> GetAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        // Один запрос — заказы по обоим статусам разом (COUNT с условием, не два похода в БД).
        var orderStats = await db.Orders.AsNoTracking()
            .Where(o => o.SellerId == sellerId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                New = g.Count(o => o.Status == OrderStatus.New),
                Accepted = g.Count(o => o.Status == OrderStatus.Accepted),
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Один запрос — товары по всем трём срезам разом.
        var productStats = await db.Products.AsNoTracking()
            .Where(p => p.SellerId == sellerId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Active = g.Count(p => p.IsActive && !p.HiddenByOwner),
                Hidden = g.Count(p => p.HiddenByOwner),
                WithoutPhoto = g.Count(p => !p.Images.Any()),
            })
            .FirstOrDefaultAsync(cancellationToken);

        // Review не хранит навигацию на Product (снимок, не агрегат витрины) — join по ProductId.
        var pendingReviews = await (
            from review in db.Reviews.AsNoTracking()
            join product in db.Products.AsNoTracking() on review.ProductId equals product.Id
            where review.Status == ReviewStatus.Pending && product.SellerId == sellerId
            select review.Id).CountAsync(cancellationToken);

        return new SellerDashboard(
            orderStats?.New ?? 0, orderStats?.Accepted ?? 0,
            productStats?.Active ?? 0, productStats?.Hidden ?? 0,
            pendingReviews, productStats?.WithoutPhoto ?? 0);
    }
}
