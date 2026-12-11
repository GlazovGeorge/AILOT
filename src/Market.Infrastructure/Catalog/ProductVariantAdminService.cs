using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductVariantAdminService"/>
internal sealed class ProductVariantAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : IProductVariantAdminService
{
    public async Task<ProductVariantsView?> GetAsync(
        string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var variants = product.Variants
            .OrderBy(v => v.Code)
            .Select(v => new ProductVariantItem(v.Id, v.Code, v.Name, v.PriceKopecks, v.StockQuantity))
            .ToList();
        return new ProductVariantsView(product.Id, product.Name, variants);
    }

    public async Task<ProductVariantOperationResult> CreateAsync(
        string sellerUserId, int productId, VariantInput input, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductVariantOperationResult.NotFound();
        }

        if (string.IsNullOrWhiteSpace(input.Code))
        {
            return ProductVariantOperationResult.Failure("Код варианта не может быть пустым.");
        }

        if (product.Variants.Any(v => v.Code == input.Code))
        {
            return ProductVariantOperationResult.Failure($"Код «{input.Code}» уже занят другим вариантом этого товара.");
        }

        try
        {
            product.AddVariant(input.Code, input.Name, input.PriceKopecks, input.StockQuantity);
        }
        catch (ArgumentException ex)
        {
            return ProductVariantOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductVariantCreate", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: вариант «{input.Code}» создан"),
            cancellationToken);
        return ProductVariantOperationResult.Success();
    }

    public async Task<ProductVariantOperationResult> UpdateAsync(
        string sellerUserId, int productId, int variantId, VariantUpdateInput input,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductVariantOperationResult.NotFound();
        }

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
        {
            return ProductVariantOperationResult.NotFound();
        }

        try
        {
            // ProductVariant.UpdateDetails — internal (агрегат владеет вариантами, правка идёт
            // только через Product). UpsertVariant по уже существующему коду обновляет вариант
            // на месте, не создаёт новый — тот же путь, что использует импорт.
            product.UpsertVariant(variant.Code, input.Name, input.PriceKopecks, input.StockQuantity);
        }
        catch (ArgumentException ex)
        {
            return ProductVariantOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductVariantUpdate", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: вариант «{variant.Code}» изменён"),
            cancellationToken);
        return ProductVariantOperationResult.Success();
    }

    public async Task<ProductVariantOperationResult> DeleteAsync(
        string sellerUserId, int productId, int variantId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductVariantOperationResult.NotFound();
        }

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
        {
            return ProductVariantOperationResult.NotFound();
        }

        var removedCode = variant.Code;
        product.RemoveVariant(variant);
        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductVariantDelete", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: вариант «{removedCode}» удалён"),
            cancellationToken);
        return ProductVariantOperationResult.Success();
    }

    private async Task<Product?> FindOwnedProductAsync(
        string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        return await db.Products
            .Include(p => p.Variants)
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
    }

    private Task InvalidateAsync(Product product, CancellationToken cancellationToken) =>
        cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
}
