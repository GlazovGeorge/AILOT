using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class ProductConsoleServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_NoFilter_ReturnsProductsOfBothSellers()
    {
        var (_, _, productAId, productBId) = await SeedTwoSellerProductsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var page = await service.ListAsync(EmptyFilter(), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == productAId);
        Assert.Contains(page.Items, i => i.Id == productBId);
    }

    [Fact]
    public async Task ListAsync_FilteredBySeller_ReturnsOnlyThatSellersProducts()
    {
        var (sellerAId, _, productAId, productBId) = await SeedTwoSellerProductsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var page = await service.ListAsync(
            EmptyFilter() with { SellerId = sellerAId }, "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == productAId);
        Assert.DoesNotContain(page.Items, i => i.Id == productBId);
    }

    [Fact]
    public async Task ListAsync_ReportsVariantCountAndMinPriceAcrossBaseAndVariants()
    {
        var (_, _, productAId, _) = await SeedTwoSellerProductsAsync();

        await using var db = TestDbContextFactory.Create();
        var product = await db.Products.FindAsync(productAId);
        product!.AddVariant("V1", "Вариант дешевле", 5000, 1);
        await db.SaveChangesAsync(CancellationToken.None);

        await using var readDb = TestDbContextFactory.Create();
        var service = new ProductConsoleService(readDb, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var page = await service.ListAsync(EmptyFilter(), "name", "asc", 1, 200, CancellationToken.None);

        var item = page.Items.Single(i => i.Id == productAId);
        Assert.Equal(1, item.VariantCount);
        Assert.Equal(5000, item.PriceFromKopecks);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        Assert.Null(await service.GetAsync(-1, CancellationToken.None));
    }

    [Fact]
    public async Task HideAsync_EmptyReason_ReturnsValidationFailedAndDoesNotHide()
    {
        var (_, _, productAId, _) = await SeedTwoSellerProductsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.HideAsync(productAId, "  ", "owner", "Владелец", CancellationToken.None);
        Assert.Equal(ProductConsoleOperationOutcome.ValidationFailed, result.Outcome);

        var details = await service.GetAsync(productAId, CancellationToken.None);
        Assert.False(details!.HiddenByOwner);
    }

    [Fact]
    public async Task HideAsync_ThenUnhideAsync_RoundTrips()
    {
        var (_, _, productAId, _) = await SeedTwoSellerProductsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var hideResult = await service.HideAsync(productAId, "Подделка бренда.", "owner", "Владелец", CancellationToken.None);
        Assert.Equal(ProductConsoleOperationOutcome.Success, hideResult.Outcome);

        var hidden = await service.GetAsync(productAId, CancellationToken.None);
        Assert.True(hidden!.HiddenByOwner);
        Assert.Equal("Подделка бренда.", hidden.HiddenReason);

        var unhideResult = await service.UnhideAsync(productAId, "owner", "Владелец", CancellationToken.None);
        Assert.Equal(ProductConsoleOperationOutcome.Success, unhideResult.Outcome);

        var visible = await service.GetAsync(productAId, CancellationToken.None);
        Assert.False(visible!.HiddenByOwner);
        Assert.Equal(string.Empty, visible.HiddenReason);
    }

    [Fact]
    public async Task HideAsync_UnknownId_ReturnsNotFound()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ProductConsoleService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.HideAsync(-1, "Причина", "owner", "Владелец", CancellationToken.None);
        Assert.Equal(ProductConsoleOperationOutcome.NotFound, result.Outcome);
    }

    private static ProductConsoleFilter EmptyFilter() => new(null, null, null, null, null);

    private static async Task<(int SellerAId, int SellerBId, int ProductAId, int ProductBId)> SeedTwoSellerProductsAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var sellerA = new Seller(
            Slug.Create("console-product-seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание",
            "Наличные", "Курьером");
        var sellerB = new Seller(
            Slug.Create("console-product-seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание",
            "Наличные", "Курьером");
        var productA = new Product(
            Slug.Create("console-product-a-" + Guid.NewGuid().ToString("N")), sellerA, category, "Товар А", "SKU-A",
            "Кратко", "<p>Полно</p>", 10000, 3);
        var productB = new Product(
            Slug.Create("console-product-b-" + Guid.NewGuid().ToString("N")), sellerB, category, "Товар Б", "SKU-B",
            "Кратко", "<p>Полно</p>", 20000, 3);

        setup.Categories.Add(category);
        setup.Sellers.AddRange(sellerA, sellerB);
        setup.Products.AddRange(productA, productB);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (sellerA.Id, sellerB.Id, productA.Id, productB.Id);
    }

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
