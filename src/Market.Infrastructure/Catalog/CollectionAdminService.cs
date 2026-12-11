using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="ICollectionAdminService"/>
internal sealed class CollectionAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : ICollectionAdminService
{
    public async Task<IReadOnlyList<CollectionAdminItem>> ListAsync(CancellationToken cancellationToken)
    {
        var collections = await db.Collections.AsNoTracking()
            .OrderBy(c => c.Order)
            .Select(c => new { Collection = c, ProductCount = c.Products.Count() })
            .ToListAsync(cancellationToken);

        return collections
            .Select(x => new CollectionAdminItem(x.Collection.Id, x.Collection.Name, x.Collection.Order, x.Collection.IsVisible, x.ProductCount))
            .ToList();
    }

    public async Task<CollectionDetails?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.AsNoTracking()
            .Include(c => c.Products).ThenInclude(p => p.Product).ThenInclude(p => p.Seller)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return null;
        }

        var products = collection.Products
            .OrderBy(p => p.Order)
            .Select(p => new CollectionProductItem(p.Id, p.ProductId, p.Product.Name, p.Product.Seller.Name, p.Order))
            .ToList();

        return new CollectionDetails(collection.Id, collection.Name, collection.Order, collection.IsVisible, products);
    }

    public async Task<CollectionOperationResult> CreateAsync(
        string name, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var maxOrder = await db.Collections.AsNoTracking().Select(c => (int?)c.Order).MaxAsync(cancellationToken);
        var order = (maxOrder ?? -1) + 1;

        Collection collection;
        try
        {
            collection = new Collection(name, order);
        }
        catch (ArgumentException ex)
        {
            return CollectionOperationResult.Failure(ex.Message);
        }

        db.Collections.Add(collection);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "CollectionCreate", "Collection", collection.Id.ToString(), $"Подборка «{collection.Name}» создана"),
            cancellationToken);
        return CollectionOperationResult.CreatedResult(collection.Id);
    }

    public async Task<CollectionOperationResult> RenameAsync(
        int id, string name, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        try
        {
            collection.Rename(name);
        }
        catch (ArgumentException ex)
        {
            return CollectionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "CollectionRename", "Collection", id.ToString(), $"Подборка переименована в «{name}»"),
            cancellationToken);
        return CollectionOperationResult.Success();
    }

    public Task<CollectionOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetVisibleAsync(id, visible: true, actingUserId, actingUserName, cancellationToken);

    public Task<CollectionOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetVisibleAsync(id, visible: false, actingUserId, actingUserName, cancellationToken);

    private async Task<CollectionOperationResult> SetVisibleAsync(
        int id, bool visible, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        if (visible)
        {
            collection.Activate();
        }
        else
        {
            collection.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, visible ? "CollectionActivate" : "CollectionDeactivate", "Collection",
                id.ToString(), $"Подборка «{collection.Name}» {(visible ? "включена" : "выключена")}"),
            cancellationToken);
        return CollectionOperationResult.Success();
    }

    public Task<CollectionOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: -1, cancellationToken);

    public Task<CollectionOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: 1, cancellationToken);

    private async Task<CollectionOperationResult> SwapWithSiblingAsync(int id, int direction, CancellationToken cancellationToken)
    {
        var collections = await db.Collections.OrderBy(c => c.Order).ThenBy(c => c.Id).ToListAsync(cancellationToken);
        var index = collections.FindIndex(c => c.Id == id);
        if (index < 0)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        var swapWithIndex = index + direction;
        if (swapWithIndex < 0 || swapWithIndex >= collections.Count)
        {
            return CollectionOperationResult.Failure("Подборка уже на краю списка.");
        }

        var current = collections[index];
        var swapWith = collections[swapWithIndex];
        var currentOrder = current.Order;
        current.SetOrder(swapWith.Order);
        swapWith.SetOrder(currentOrder);

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        return CollectionOperationResult.Success();
    }

    public async Task<CollectionOperationResult> AddProductAsync(
        int id, int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return CollectionOperationResult.Failure("Товар не найден.");
        }

        try
        {
            collection.AddProduct(product);
        }
        catch (InvalidOperationException ex)
        {
            return CollectionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CollectionProductAdd", "Collection", id.ToString(),
                $"Подборка «{collection.Name}»: товар «{product.Name}» добавлен"),
            cancellationToken);
        return CollectionOperationResult.Success();
    }

    public async Task<CollectionOperationResult> RemoveProductAsync(
        int id, int collectionProductId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.Include(c => c.Products).ThenInclude(p => p.Product)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        var item = collection.Products.FirstOrDefault(p => p.Id == collectionProductId);
        if (item is null)
        {
            return CollectionOperationResult.Failure("Товар не найден в подборке.");
        }

        var removedName = item.Product.Name;
        collection.RemoveProduct(item);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CollectionProductRemove", "Collection", id.ToString(),
                $"Подборка «{collection.Name}»: товар «{removedName}» убран"),
            cancellationToken);
        return CollectionOperationResult.Success();
    }

    public Task<CollectionOperationResult> MoveProductUpAsync(int id, int collectionProductId, CancellationToken cancellationToken) =>
        SwapProductAsync(id, collectionProductId, direction: -1, cancellationToken);

    public Task<CollectionOperationResult> MoveProductDownAsync(int id, int collectionProductId, CancellationToken cancellationToken) =>
        SwapProductAsync(id, collectionProductId, direction: 1, cancellationToken);

    private async Task<CollectionOperationResult> SwapProductAsync(
        int id, int collectionProductId, int direction, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (collection is null)
        {
            return CollectionOperationResult.Failure("Подборка не найдена.");
        }

        var item = collection.Products.FirstOrDefault(p => p.Id == collectionProductId);
        if (item is null)
        {
            return CollectionOperationResult.Failure("Товар не найден в подборке.");
        }

        try
        {
            if (direction < 0)
            {
                collection.MoveProductUp(item);
            }
            else
            {
                collection.MoveProductDown(item);
            }
        }
        catch (InvalidOperationException ex)
        {
            return CollectionOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        return CollectionOperationResult.Success();
    }
}
