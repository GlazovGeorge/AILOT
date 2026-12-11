using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <inheritdoc cref="ISellerQueries"/>
internal sealed class SellerQueries(MarketDbContext db) : ISellerQueries
{
    public async Task<IReadOnlyList<SellerSummary>> GetActiveSellersAsync(CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.State == SellerState.Active)
            .OrderBy(s => s.Name)
            .Select(s => new SellerSummary(s, db.Products.Count(p => p.SellerId == s.Id && p.IsActive)))
            .ToListAsync(cancellationToken);

    public async Task<int> GetActiveSellerCountAsync(CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking().CountAsync(s => s.State == SellerState.Active, cancellationToken);

    public async Task<(Seller Seller, Paged<Product> Products)?> GetSellerAsync(
        string sellerSlug, int page, CancellationToken cancellationToken)
    {
        Slug slug;
        try
        {
            slug = Slug.Create(sellerSlug);
        }
        catch (ArgumentException)
        {
            return null;
        }

        var seller = await db.Sellers.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Slug == slug && s.State == SellerState.Active, cancellationToken);
        if (seller is null)
        {
            return null;
        }

        var query = db.Products.AsNoTracking()
            .Where(p => p.SellerId == seller.Id && p.IsActive)
            .OrderBy(p => p.Name)
            .Include(p => p.Images);

        var products = await Paging.ToPagedAsync(query, page, cancellationToken);
        return (seller, products);
    }

    public async Task<IReadOnlyDictionary<int, Seller>> GetByIdsAsync(
        IReadOnlyList<int> sellerIds, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);
}
