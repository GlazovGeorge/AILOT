using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Catalog;

public class ProductDocumentAdminServiceTests : InfrastructureTestBase
{
    // "%PDF-1.4" — минимальный настоящий заголовок, который DocumentProcessor.IsPdf распознаёт
    // по сигнатуре, не обязан быть валидным PDF целиком для проверки прохождения загрузки.
    private static readonly byte[] PdfBytes = "%PDF-1.4\n%%EOF"u8.ToArray();
    private static readonly byte[] NotPdfBytes = [1, 2, 3, 4];

    private readonly string _imagesRoot =
        Path.Combine(Path.GetTempPath(), "market2-doc-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task UploadAsync_ValidPdf_SavesDocumentAndFile()
    {
        var (userId, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadAsync(userId, productId, "Инструкция", PdfBytes, _imagesRoot, CancellationToken.None);

        Assert.Equal(ProductDocumentOutcome.Success, result.Outcome);
        var view = await service.GetAsync(userId, productId, CancellationToken.None);
        var document = Assert.Single(view!.Documents);
        Assert.Equal("Инструкция", document.Title);
        Assert.True(File.Exists(Path.Combine(_imagesRoot, document.FilePath.Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public async Task UploadAsync_NotPdf_ReturnsFailureWithoutSavingFile()
    {
        var (userId, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadAsync(userId, productId, "Инструкция", NotPdfBytes, _imagesRoot, CancellationToken.None);

        Assert.Equal(ProductDocumentOutcome.ValidationFailed, result.Outcome);
        Assert.NotEmpty(result.Errors);
        var view = await service.GetAsync(userId, productId, CancellationToken.None);
        Assert.Empty(view!.Documents);
    }

    [Fact]
    public async Task UploadAsync_ForeignProduct_ReturnsNotFound()
    {
        var (_, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadAsync(
            "someone-else-" + Guid.NewGuid(), productId, "Инструкция", PdfBytes, _imagesRoot, CancellationToken.None);

        Assert.Equal(ProductDocumentOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task DeleteAsync_ExistingDocument_DeletesFileAndRow()
    {
        var (userId, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.UploadAsync(userId, productId, "Инструкция", PdfBytes, _imagesRoot, CancellationToken.None);
        var view = await service.GetAsync(userId, productId, CancellationToken.None);
        var document = view!.Documents.Single();
        var filePath = Path.Combine(_imagesRoot, document.FilePath.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(filePath));

        var result = await service.DeleteAsync(userId, productId, document.Id, _imagesRoot, CancellationToken.None);

        Assert.Equal(ProductDocumentOutcome.Success, result.Outcome);
        Assert.False(File.Exists(filePath));
        var afterDelete = await service.GetAsync(userId, productId, CancellationToken.None);
        Assert.Empty(afterDelete!.Documents);
    }

    [Fact]
    public async Task MoveUpAsync_SecondDocument_SwapsOrder()
    {
        var (userId, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.UploadAsync(userId, productId, "Первый", PdfBytes, _imagesRoot, CancellationToken.None);
        await service.UploadAsync(userId, productId, "Второй", PdfBytes, _imagesRoot, CancellationToken.None);
        var before = await service.GetAsync(userId, productId, CancellationToken.None);
        var second = before!.Documents.Single(d => d.Title == "Второй");

        var result = await service.MoveUpAsync(userId, productId, second.Id, CancellationToken.None);

        Assert.Equal(ProductDocumentOutcome.Success, result.Outcome);
        var after = await service.GetAsync(userId, productId, CancellationToken.None);
        Assert.Equal("Второй", after!.Documents.OrderBy(d => d.DisplayOrder).First().Title);
    }

    private static async Task<(string UserId, int ProductId)> SeedProductAsync()
    {
        var userId = "user-" + Guid.NewGuid();
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N");
        var seller = Seller.Register(Slug.Create("doc-seller-" + suffix), "Продавец документов", "Описание", userId);
        seller.Approve();
        var category = new Category(Slug.Create("doc-cat-" + suffix), "Категория", 0);
        var product = new Product(
            Slug.Create("doc-product-" + suffix), seller, category, "Товар с документами", "SKU", "Кратко", "<p>Полно</p>", 10000, 5);
        setup.Sellers.Add(seller);
        setup.Categories.Add(category);
        setup.Products.Add(product);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (userId, product.Id);
    }

    private ProductDocumentAdminService CreateService(MarketDbContext db) =>
        new(db, new DocumentProcessor(), new NoOpCacheInvalidator(), Options.Create(new ImageProcessingOptions()), new NoOpAuditLog());

    private sealed class NoOpCacheInvalidator : ICatalogCacheInvalidator
    {
        public Task InvalidateProductAsync(
            string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerStateAsync(
            string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateSiteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidatePageAsync(string pageSlug, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateHomeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
