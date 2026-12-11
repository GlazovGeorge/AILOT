using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <inheritdoc cref="IPromoQueries"/>
internal sealed class PromoQueries(MarketDbContext db) : IPromoQueries
{
    public async Task<IReadOnlyList<Banner>> GetActiveBannersAsync(CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;

        // Срок показа сравнивается на сервере БД (запрос переводим в SQL целиком), но
        // Banner.IsActiveNow — тот же расчёт для консоли и тестов; дублирование условия здесь
        // неизбежно, потому что LINQ-to-SQL не умеет звать метод домена внутри Where.
        return await db.Banners.AsNoTracking()
            .Where(b => b.IsVisible && (b.ShowFromUtc == null || b.ShowFromUtc <= nowUtc) && (b.ShowToUtc == null || b.ShowToUtc >= nowUtc))
            .OrderBy(b => b.Order)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HomeCollection>> GetVisibleCollectionsAsync(CancellationToken cancellationToken)
    {
        var collections = await db.Collections.AsNoTracking()
            .Where(c => c.IsVisible)
            .Include(c => c.Products.OrderBy(p => p.Order))
                .ThenInclude(p => p.Product).ThenInclude(p => p.Images)
            .Include(c => c.Products)
                .ThenInclude(p => p.Product).ThenInclude(p => p.Seller)
            .OrderBy(c => c.Order)
            .ToListAsync(cancellationToken);

        return collections
            .Select(c => new HomeCollection(
                c.Id, c.Name,
                c.Products
                    .Select(p => p.Product)
                    .Where(p => p.IsActive && !p.HiddenByOwner && p.Seller.State == SellerState.Active)
                    .ToList()))
            .ToList();
    }
}
