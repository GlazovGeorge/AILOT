using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductParameterAdminService"/>
internal sealed class ProductParameterAdminService(
    MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : IProductParameterAdminService
{
    private const string CharacteristicsKey = "characteristics";

    public async Task<ProductParametersView?> GetAsync(
        string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var parameters = product.Parameters
            .OrderBy(p => p.Order)
            .Select(p => new ProductParameterItem(
                p.Id, p.CharacteristicId, p.Characteristic.Value, p.Value, RowVersionOf(p)))
            .ToList();

        var usedCharacteristicIds = product.Parameters.Select(p => p.CharacteristicId).ToHashSet();
        var available = await db.DictionaryValues.AsNoTracking()
            .Where(v => v.Dictionary.Key == CharacteristicsKey && v.IsActive && !usedCharacteristicIds.Contains(v.Id))
            .OrderBy(v => v.Order)
            .Select(v => new CharacteristicOption(v.Id, v.Value))
            .ToListAsync(cancellationToken);

        return new ProductParametersView(product.Id, product.Name, parameters, available);
    }

    public async Task<ProductParameterOperationResult> CreateAsync(
        string sellerUserId, int productId, int characteristicId, string value, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        var characteristic = await db.DictionaryValues
            .FirstOrDefaultAsync(
                v => v.Id == characteristicId && v.Dictionary.Key == CharacteristicsKey && v.IsActive,
                cancellationToken);
        if (characteristic is null)
        {
            return ProductParameterOperationResult.Failure("Выбранная характеристика недоступна.");
        }

        try
        {
            product.AddParameter(characteristic, value);
        }
        catch (ArgumentException ex)
        {
            return ProductParameterOperationResult.Failure(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return ProductParameterOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductParameterCreate", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: параметр «{characteristic.Value}» добавлен"),
            cancellationToken);
        return ProductParameterOperationResult.Success();
    }

    public async Task<ProductParameterOperationResult> UpdateAsync(
        string sellerUserId, int productId, int parameterId, string value, uint rowVersion,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        var parameter = product.Parameters.FirstOrDefault(p => p.Id == parameterId);
        if (parameter is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        // Значение xmin, снятое при открытии формы, — WHERE, который SaveChanges провалит,
        // если строку успели изменить (тот же приём, что CategoryAdminService.UpdateAsync).
        db.Entry(parameter).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            product.UpdateParameterValue(parameter, value);
        }
        catch (ArgumentException ex)
        {
            return ProductParameterOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(parameter).State = EntityState.Detached;
            return ProductParameterOperationResult.ConflictResult();
        }

        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductParameterUpdate", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: параметр «{parameter.Characteristic.Value}» изменён"),
            cancellationToken);
        return ProductParameterOperationResult.Success();
    }

    public async Task<ProductParameterOperationResult> DeleteAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        var parameter = product.Parameters.FirstOrDefault(p => p.Id == parameterId);
        if (parameter is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        var removedName = parameter.Characteristic.Value;
        product.RemoveParameter(parameter);
        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductParameterDelete", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: параметр «{removedName}» удалён"),
            cancellationToken);
        return ProductParameterOperationResult.Success();
    }

    public Task<ProductParameterOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken) =>
        SwapAsync(sellerUserId, productId, parameterId, direction: -1, cancellationToken);

    public Task<ProductParameterOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken) =>
        SwapAsync(sellerUserId, productId, parameterId, direction: 1, cancellationToken);

    private async Task<ProductParameterOperationResult> SwapAsync(
        string sellerUserId, int productId, int parameterId, int direction, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        var parameter = product.Parameters.FirstOrDefault(p => p.Id == parameterId);
        if (parameter is null)
        {
            return ProductParameterOperationResult.NotFound();
        }

        try
        {
            if (direction < 0)
            {
                product.MoveParameterUp(parameter);
            }
            else
            {
                product.MoveParameterDown(parameter);
            }
        }
        catch (InvalidOperationException ex)
        {
            return ProductParameterOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        return ProductParameterOperationResult.Success();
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
            .Include(p => p.Parameters).ThenInclude(pp => pp.Characteristic)
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
    }

    private uint RowVersionOf(ProductParameter parameter) => db.Entry(parameter).Property<uint>("xmin").CurrentValue;

    private Task InvalidateAsync(Product product, CancellationToken cancellationToken) =>
        cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
}
