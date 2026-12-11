using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductDocumentAdminService"/>
internal sealed class ProductDocumentAdminService(
    MarketDbContext db, DocumentProcessor documentProcessor, ICatalogCacheInvalidator cacheInvalidator,
    IOptions<ImageProcessingOptions> options, IAuditLog auditLog)
    : IProductDocumentAdminService
{
    public async Task<ProductDocumentsView?> GetAsync(
        string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var documents = product.Documents
            .OrderBy(d => d.DisplayOrder)
            .Select(d => new ProductDocumentItem(d.Id, d.Title, d.FilePath, d.SizeBytes, d.DisplayOrder))
            .ToList();
        return new ProductDocumentsView(product.Id, product.Name, documents);
    }

    public async Task<ProductDocumentOperationResult> UploadAsync(
        string sellerUserId, int productId, string title, byte[] content, string imagesRoot,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductDocumentOperationResult.NotFound();
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return ProductDocumentOperationResult.Failure("Укажите название документа.");
        }

        var maxBytes = options.Value.MaxUploadBytes;
        if (content.LongLength > maxBytes)
        {
            return ProductDocumentOperationResult.Failure($"Файл больше {maxBytes / (1024 * 1024)} МБ.");
        }

        if (!DocumentProcessor.IsPdf(content))
        {
            return ProductDocumentOperationResult.Failure("Файл не распознан как PDF.");
        }

        var relativePath = documentProcessor.Save(content, imagesRoot, product.Slug.Value);
        product.AddDocument(title.Trim(), relativePath, content.LongLength);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            documentProcessor.Delete(imagesRoot, relativePath);
            throw;
        }

        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductDocumentUpload", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: документ «{title.Trim()}» загружен"),
            cancellationToken);
        return ProductDocumentOperationResult.Success();
    }

    public Task<ProductDocumentOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int documentId, CancellationToken cancellationToken) =>
        ReorderAsync(sellerUserId, productId, documentId, (p, document) => p.MoveDocumentUp(document), cancellationToken);

    public Task<ProductDocumentOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int documentId, CancellationToken cancellationToken) =>
        ReorderAsync(sellerUserId, productId, documentId, (p, document) => p.MoveDocumentDown(document), cancellationToken);

    public async Task<ProductDocumentOperationResult> DeleteAsync(
        string sellerUserId, int productId, int documentId, string imagesRoot, CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductDocumentOperationResult.NotFound();
        }

        var document = product.Documents.FirstOrDefault(d => d.Id == documentId);
        if (document is null)
        {
            return ProductDocumentOperationResult.NotFound();
        }

        var filePath = document.FilePath;
        var title = document.Title;
        product.RemoveDocument(document);
        await db.SaveChangesAsync(cancellationToken);
        documentProcessor.Delete(imagesRoot, filePath);
        await InvalidateAsync(product, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                sellerUserId, product.Seller.Name, "ProductDocumentDelete", "Product", product.Id.ToString(),
                $"Товар «{product.Name}»: документ «{title}» удалён"),
            cancellationToken);
        return ProductDocumentOperationResult.Success();
    }

    private async Task<ProductDocumentOperationResult> ReorderAsync(
        string sellerUserId, int productId, int documentId, Action<Product, ProductDocument> move,
        CancellationToken cancellationToken)
    {
        var product = await FindOwnedProductAsync(sellerUserId, productId, cancellationToken);
        if (product is null)
        {
            return ProductDocumentOperationResult.NotFound();
        }

        var document = product.Documents.FirstOrDefault(d => d.Id == documentId);
        if (document is null)
        {
            return ProductDocumentOperationResult.NotFound();
        }

        try
        {
            move(product, document);
        }
        catch (InvalidOperationException ex)
        {
            return ProductDocumentOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await InvalidateAsync(product, cancellationToken);
        return ProductDocumentOperationResult.Success();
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
            .Include(p => p.Documents)
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
    }

    private Task InvalidateAsync(Product product, CancellationToken cancellationToken) =>
        cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
}
