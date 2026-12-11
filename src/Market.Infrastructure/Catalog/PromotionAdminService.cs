using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IPromotionAdminService"/>
internal sealed class PromotionAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : IPromotionAdminService
{
    public async Task<IReadOnlyList<PromotionAdminItem>> ListAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return [];
        }

        var promotions = await db.Promotions.AsNoTracking()
            .Where(p => p.SellerId == sellerId)
            .OrderByDescending(p => p.FromUtc)
            .Select(p => new { Promotion = p, ProductCount = p.Products.Count() })
            .ToListAsync(cancellationToken);

        return promotions
            .Select(x => new PromotionAdminItem(
                x.Promotion.Id, x.Promotion.Name, x.Promotion.FromUtc, x.Promotion.ToUtc, x.Promotion.DiscountType,
                x.Promotion.Value, x.Promotion.IsActive, x.ProductCount))
            .ToList();
    }

    public async Task<PromotionDetails?> GetAsync(string sellerUserId, int id, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        var promotion = await db.Promotions.AsNoTracking()
            .Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);
        if (promotion is null)
        {
            return null;
        }

        var products = promotion.Products
            .Select(pp => new PromotionProductItem(pp.Id, pp.ProductId, pp.Product.Name, pp.Product.Variants.Count > 0))
            .ToList();

        return new PromotionDetails(
            promotion.Id, promotion.Name, promotion.FromUtc, promotion.ToUtc, promotion.DiscountType,
            promotion.Value, promotion.IsActive, products);
    }

    public async Task<PromotionOperationResult> CreateAsync(
        string sellerUserId, PromotionInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromotionOperationResult.Failure("Профиль продавца не найден.");
        }

        Promotion promotion;
        try
        {
            promotion = new Promotion(sellerId.Value, input.Name, input.FromUtc, input.ToUtc, input.DiscountType, input.Value);
        }
        catch (ArgumentException ex)
        {
            return PromotionOperationResult.Failure(ex.Message);
        }

        db.Promotions.Add(promotion);
        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "PromotionCreate", "Promotion", promotion.Id.ToString(), $"Акция «{promotion.Name}» создана"),
            cancellationToken);
        return PromotionOperationResult.CreatedResult(promotion.Id);
    }

    public async Task<PromotionOperationResult> UpdateAsync(
        string sellerUserId, int id, PromotionInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromotionOperationResult.NotFound();
        }

        var promotion = await db.Promotions.Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Category)
            .Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);
        if (promotion is null)
        {
            return PromotionOperationResult.NotFound();
        }

        try
        {
            promotion.UpdateDetails(input.Name, input.FromUtc, input.ToUtc, input.DiscountType, input.Value);
        }
        catch (ArgumentException ex)
        {
            return PromotionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductsAsync(promotion, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "PromotionUpdate", "Promotion", id.ToString(), $"Акция «{promotion.Name}» изменена"),
            cancellationToken);
        return PromotionOperationResult.Success();
    }

    public Task<PromotionOperationResult> ActivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(sellerUserId, id, active: true, actingUserId, actingUserName, cancellationToken);

    public Task<PromotionOperationResult> DeactivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(sellerUserId, id, active: false, actingUserId, actingUserName, cancellationToken);

    private async Task<PromotionOperationResult> SetActiveAsync(
        string sellerUserId, int id, bool active, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromotionOperationResult.NotFound();
        }

        var promotion = await db.Promotions.Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Category)
            .Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);
        if (promotion is null)
        {
            return PromotionOperationResult.NotFound();
        }

        if (active)
        {
            promotion.Activate();
        }
        else
        {
            promotion.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductsAsync(promotion, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, active ? "PromotionActivate" : "PromotionDeactivate", "Promotion",
                id.ToString(), $"Акция «{promotion.Name}» {(active ? "включена" : "выключена")}"),
            cancellationToken);
        return PromotionOperationResult.Success();
    }

    public async Task<PromotionOperationResult> AddProductAsync(
        string sellerUserId, int id, int productId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromotionOperationResult.NotFound();
        }

        var promotion = await db.Promotions.Include(p => p.Products)
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);
        if (promotion is null)
        {
            return PromotionOperationResult.NotFound();
        }

        // Только свои товары — чужой товар отклоняется понятной ошибкой формы,
        // не поиском (SellerId в условии делает чужой товар неотличимым от несуществующего).
        var product = await db.Products.Include(p => p.Category).Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
        if (product is null)
        {
            return PromotionOperationResult.Failure("Товар не найден.");
        }

        try
        {
            promotion.AddProduct(product);
        }
        catch (InvalidOperationException ex)
        {
            return PromotionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "PromotionProductAdd", "Promotion", id.ToString(),
                $"Акция «{promotion.Name}»: товар «{product.Name}» добавлен"),
            cancellationToken);
        return PromotionOperationResult.Success();
    }

    public async Task<PromotionOperationResult> RemoveProductAsync(
        string sellerUserId, int id, int promotionProductId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromotionOperationResult.NotFound();
        }

        var promotion = await db.Promotions.Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Category)
            .Include(p => p.Products).ThenInclude(pp => pp.Product).ThenInclude(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == id && p.SellerId == sellerId, cancellationToken);
        if (promotion is null)
        {
            return PromotionOperationResult.NotFound();
        }

        var item = promotion.Products.FirstOrDefault(pp => pp.Id == promotionProductId);
        if (item is null)
        {
            return PromotionOperationResult.Failure("Товар не найден в акции.");
        }

        var removedProduct = item.Product;
        promotion.RemoveProduct(item);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            removedProduct.Slug.Value, [removedProduct.Category.Slug.Value], removedProduct.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "PromotionProductRemove", "Promotion", id.ToString(),
                $"Акция «{promotion.Name}»: товар «{removedProduct.Name}» убран"),
            cancellationToken);
        return PromotionOperationResult.Success();
    }

    // Правка условий или включённости акции меняет цену показа сразу у всех её товаров —
    // сбрасывается страница каждого, не только что тронутого.
    private async Task InvalidateProductsAsync(Promotion promotion, CancellationToken cancellationToken)
    {
        foreach (var item in promotion.Products)
        {
            await cacheInvalidator.InvalidateProductAsync(
                item.Product.Slug.Value, [item.Product.Category.Slug.Value], item.Product.Seller.Slug.Value, cancellationToken);
        }
    }

    private async Task<int?> ResolveSellerIdAsync(string sellerUserId, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
}
