using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="ICartPricingService"/>
internal sealed class CartPricingService(MarketDbContext db) : ICartPricingService
{
    public async Task<CartSummary> CalculateAsync(
        IReadOnlyList<CartLineRequest> lines, CancellationToken cancellationToken)
    {
        var productIds = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Include(p => p.Seller)
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var promotions = await PromotionsByProductIdAsync(db, productIds, cancellationToken);
        return CartLineCalculator.Calculate(lines, products, promotions, DateTime.UtcNow);
    }

    // Общий приём для корзины и оформления (OrderPlacementService) — акции выбираются одним
    // запросом на все товары строки, не по одной на товар.
    internal static async Task<IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>>> PromotionsByProductIdAsync(
        MarketDbContext db, IReadOnlyList<int> productIds, CancellationToken cancellationToken)
    {
        var links = await db.PromotionProducts
            .AsNoTracking()
            .Where(pp => productIds.Contains(pp.ProductId) && pp.Promotion.IsActive)
            .Select(pp => new { pp.ProductId, pp.Promotion })
            .ToListAsync(cancellationToken);

        return links
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<Promotion>)g.Select(x => x.Promotion).ToList());
    }
}
