using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductConsoleService"/>
internal sealed class ProductConsoleService(
    MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : IProductConsoleService
{
    public async Task<ProductConsolePage> ListAsync(
        ProductConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = ApplyFilter(db.Products.AsNoTracking(), filter);
        var totalCount = await filtered.CountAsync(cancellationToken);

        var joined =
            from p in filtered
            join s in db.Sellers.AsNoTracking() on p.SellerId equals s.Id
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id
            select new { Product = p, SellerName = s.Name, CategoryName = c.Name };

        // Порядок Where→Join→OrderBy→Select→Skip→Take анонимными типами до самого материализующего
        // Select — иначе EF не транслирует сортировку поверх проекции с подзапросом (см. урок
        // в задаче о заказах площадки: OrderBy после конструирования своей записи не переводится в SQL).
        var descending = direction == "desc";
        var ordered = sort switch
        {
            "seller" => descending
                ? joined.OrderByDescending(x => x.SellerName)
                : joined.OrderBy(x => x.SellerName),
            "category" => descending
                ? joined.OrderByDescending(x => x.CategoryName)
                : joined.OrderBy(x => x.CategoryName),
            "price" => descending
                ? joined.OrderByDescending(x => x.Product.PriceKopecks)
                : joined.OrderBy(x => x.Product.PriceKopecks),
            _ => descending
                ? joined.OrderByDescending(x => x.Product.Name)
                : joined.OrderBy(x => x.Product.Name),
        };

        var page = Math.Max(pageNumber, 1);
        var rows = await ordered
            .Select(x => new
            {
                x.Product.Id,
                x.Product.Name,
                x.SellerName,
                x.CategoryName,
                VariantCount = x.Product.Variants.Count(),
                MinVariantPrice = x.Product.Variants.Select(v => (long?)v.PriceKopecks).Min(),
                x.Product.PriceKopecks,
                x.Product.IsActive,
                x.Product.HiddenByOwner,
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new ProductConsoleItem(
                r.Id, r.Name, r.SellerName, r.CategoryName, r.VariantCount,
                Math.Min(r.PriceKopecks, r.MinVariantPrice ?? long.MaxValue), r.IsActive, r.HiddenByOwner))
            .ToList();

        return new ProductConsolePage(items, totalCount);
    }

    public async Task<ProductConsoleDetails?> GetAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Seller)
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var variants = product.Variants
            .Select(v => new ProductConsoleVariant(v.Code, v.Name, v.PriceKopecks, v.StockQuantity))
            .ToList();

        return new ProductConsoleDetails(
            product.Id, product.Slug.Value, product.Name, product.Sku, product.ShortDescription,
            product.DescriptionHtml, product.PriceKopecks, product.StockQuantity, product.IsActive,
            product.SellerId, product.Seller.Name, product.Seller.Slug.Value, product.CategoryId,
            product.Category.Name, product.HiddenByOwner, product.HiddenReason, variants, product.Images.Count,
            product.Manufacturer, product.VerifiedByOwner);
    }

    public async Task<ProductConsoleOperationResult> HideAsync(
        int productId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleOperationResult.NotFound();
        }

        try
        {
            product.HideByOwner(reason);
        }
        catch (ArgumentException ex)
        {
            return ProductConsoleOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductHide", "Product", product.Id.ToString(),
                $"Товар «{product.Name}» скрыт с витрины — причина: {reason}"),
            cancellationToken);

        return ProductConsoleOperationResult.Success();
    }

    public async Task<ProductConsoleOperationResult> UnhideAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleOperationResult.NotFound();
        }

        product.UnhideByOwner();
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductUnhide", "Product", product.Id.ToString(),
                $"Товар «{product.Name}» возвращён на витрину"),
            cancellationToken);

        return ProductConsoleOperationResult.Success();
    }

    public async Task<ProductConsoleOperationResult> VerifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleOperationResult.NotFound();
        }

        product.VerifyByOwner();
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductVerify", "Product", product.Id.ToString(),
                $"Товар «{product.Name}» отмечен «Проверено площадкой»"),
            cancellationToken);

        return ProductConsoleOperationResult.Success();
    }

    public async Task<ProductConsoleOperationResult> UnverifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleOperationResult.NotFound();
        }

        product.UnverifyByOwner();
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductUnverify", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: отметка «Проверено площадкой» снята"),
            cancellationToken);

        return ProductConsoleOperationResult.Success();
    }

    private static IQueryable<Product> ApplyFilter(IQueryable<Product> query, ProductConsoleFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + EscapeLike(filter.Search.Trim()) + "%";
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern, @"\") || EF.Functions.ILike(p.Sku, pattern, @"\"));
        }

        if (filter.SellerId is { } sellerId)
        {
            query = query.Where(p => p.SellerId == sellerId);
        }

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        if (filter.IsActive is { } isActive)
        {
            query = query.Where(p => p.IsActive == isActive);
        }

        if (filter.HiddenByOwner is { } hiddenByOwner)
        {
            query = query.Where(p => p.HiddenByOwner == hiddenByOwner);
        }

        return query;
    }

    // Тот же приём, что CatalogQueries.SearchAsync и ProductAdminService — отдельная копия,
    // не общий метод: у каждого потребителя свой запросный модуль, менять чужой не входит в задачу.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
