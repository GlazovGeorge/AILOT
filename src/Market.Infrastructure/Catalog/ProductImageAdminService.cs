using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductImageAdminService"/>
internal sealed class ProductImageAdminService(
    MarketDbContext db, ImageProcessor imageProcessor, ICatalogCacheInvalidator cacheInvalidator,
    IOptions<ImageProcessingOptions> options, IAuditLog auditLog)
    : IProductImageAdminService
{
    public async Task<ProductImagesView?> GetAsync(
        string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var images = product.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => new ProductImageItem(i.Id, i.FilePath, i.Width, i.Height, i.DisplayOrder))
            .ToList();
        return new ProductImagesView(product.Id, product.Name, images);
    }

    public async Task<ProductImageOperationResult> UploadAsync(
        string sellerUserId, int productId, IReadOnlyList<UploadedImageContent> files, string imagesRoot,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductImageOperationResult.NotFound();
        }

        if (files.Count == 0)
        {
            return ProductImageOperationResult.Failure("Выберите хотя бы один файл.");
        }

        var settings = options.Value;
        if (product.Images.Count + files.Count > settings.MaxImagesPerProduct)
        {
            return ProductImageOperationResult.Failure(
                $"У товара не может быть больше {settings.MaxImagesPerProduct} фотографий "
                    + $"(сейчас {product.Images.Count}, загружается {files.Count}).");
        }

        var oversized = files.Where(f => f.Content.LongLength > settings.MaxUploadBytes).ToList();
        if (oversized.Count > 0)
        {
            var maxMb = settings.MaxUploadBytes / (1024 * 1024);
            return ProductImageOperationResult.Failure(
                oversized.Select(f => $"Файл «{f.FileName}» больше {maxMb} МБ.").ToList());
        }

        // Обрабатываем все файлы до первой записи в БД — один нераспознанный файл откатывает
        // всю пачку, а не оставляет часть фотографий сохранённой, часть — потерянной молча.
        var processed = new List<ImageProcessor.Result>();
        var unrecognized = new List<string>();
        foreach (var file in files)
        {
            var result = imageProcessor.ProcessProductImage(
                file.Content, imagesRoot, product.Slug.Value, NextBaseName(product, processed.Count));
            if (result is null)
            {
                unrecognized.Add(file.FileName);
            }
            else
            {
                processed.Add(result);
            }
        }

        if (unrecognized.Count > 0)
        {
            foreach (var result in processed)
            {
                imageProcessor.DeleteFiles(imagesRoot, result.RelativePath);
            }

            return ProductImageOperationResult.Failure(
                unrecognized.Select(name => $"Файл «{name}» не распознан как изображение.").ToList());
        }

        var nextOrder = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.DisplayOrder) + 1;
        foreach (var result in processed)
        {
            product.AddImage(nextOrder, result.RelativePath, result.Width, result.Height);
            nextOrder++;
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductImageUpload", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: загружено фото — {processed.Count} шт."),
            cancellationToken);
        return ProductImageOperationResult.Success();
    }

    public Task<ProductImageOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int imageId, CancellationToken cancellationToken) =>
        ReorderAsync(sellerUserId, productId, imageId, (p, image) => p.MoveImageUp(image), cancellationToken);

    public Task<ProductImageOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int imageId, CancellationToken cancellationToken) =>
        ReorderAsync(sellerUserId, productId, imageId, (p, image) => p.MoveImageDown(image), cancellationToken);

    public async Task<ProductImageOperationResult> DeleteAsync(
        string sellerUserId, int productId, int imageId, string imagesRoot, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductImageOperationResult.NotFound();
        }

        var image = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return ProductImageOperationResult.NotFound();
        }

        var filePath = image.FilePath;
        product.RemoveImage(image);
        await db.SaveChangesAsync(cancellationToken);
        imageProcessor.DeleteFiles(imagesRoot, filePath);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductImageDelete", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: фото удалено"),
            cancellationToken);
        return ProductImageOperationResult.Success();
    }

    private async Task<ProductImageOperationResult> ReorderAsync(
        string sellerUserId, int productId, int imageId, Action<Product, ProductImage> move,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductImageOperationResult.NotFound();
        }

        var image = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is null)
        {
            return ProductImageOperationResult.NotFound();
        }

        try
        {
            move(product, image);
        }
        catch (InvalidOperationException ex)
        {
            return ProductImageOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        return ProductImageOperationResult.Success();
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
            .Include(p => p.Images)
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
    }

    private Task InvalidateAsync(Product product, CancellationToken cancellationToken) =>
        cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);

    // Имя файла на диске не совпадает с порядком показа — перестановка вверх/вниз меняет только
    // DisplayOrder в БД, а не переименовывает уже сохранённые файлы. Новые файлы получают номер
    // больше любого уже существующего у товара, чтобы не перезаписать чужой файл при повторной
    // загрузке после удаления одной из фотографий из середины.
    private static string NextBaseName(Product product, int offsetWithinBatch)
    {
        var maxExisting = 0;
        foreach (var image in product.Images)
        {
            var name = Path.GetFileNameWithoutExtension(image.FilePath);
            if (int.TryParse(name, out var number) && number > maxExisting)
            {
                maxExisting = number;
            }
        }

        return (maxExisting + 1 + offsetWithinBatch).ToString();
    }
}
