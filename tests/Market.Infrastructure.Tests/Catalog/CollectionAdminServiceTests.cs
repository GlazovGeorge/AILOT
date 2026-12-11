using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class CollectionAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task CreateAsync_ValidName_CreatesVisibleCollection()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.CreateAsync("Хиты продаж", "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.True(details!.IsVisible);
    }

    [Fact]
    public async Task AddProductAsync_ValidProduct_AddsToCollection()
    {
        var (collectionId, productId) = await SeedCollectionAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.AddProductAsync(collectionId, productId, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(collectionId, CancellationToken.None);
        Assert.Single(details!.Products);
    }

    [Fact]
    public async Task AddProductAsync_SameProductTwice_ReturnsFailure()
    {
        var (collectionId, productId) = await SeedCollectionAndProductAsync();

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.AddProductAsync(collectionId, productId, "owner-1", "Владелец", CancellationToken.None);
        }

        await using var second = TestDbContextFactory.Create();
        var secondService = new CollectionAdminService(second, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var result = await secondService.AddProductAsync(collectionId, productId, "owner-1", "Владелец", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task RemoveProductAsync_Existing_RemovesFromCollection()
    {
        var (collectionId, productId) = await SeedCollectionAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await service.AddProductAsync(collectionId, productId, "owner-1", "Владелец", CancellationToken.None);
        var item = (await service.GetAsync(collectionId, CancellationToken.None))!.Products.Single();

        var result = await service.RemoveProductAsync(collectionId, item.Id, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(collectionId, CancellationToken.None);
        Assert.Empty(after!.Products);
    }

    [Fact]
    public async Task MoveUpAsync_SecondCollection_SwapsOrderWithFirst()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var first = await service.CreateAsync("Первая", "owner-1", "Владелец", CancellationToken.None);
        var second = await service.CreateAsync("Вторая", "owner-1", "Владелец", CancellationToken.None);

        var result = await service.MoveUpAsync(second.CreatedId!.Value, CancellationToken.None);

        Assert.True(result.Succeeded);
        var rows = await service.ListAsync(CancellationToken.None);
        Assert.Equal(second.CreatedId, rows.OrderBy(r => r.Order).First().Id);
        Assert.Equal(first.CreatedId, rows.OrderBy(r => r.Order).Last().Id);
    }

    [Fact]
    public async Task DeactivateThenActivateAsync_TogglesIsVisible()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CollectionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var created = await service.CreateAsync("Подборка", "owner-1", "Владелец", CancellationToken.None);

        await service.DeactivateAsync(created.CreatedId!.Value, "owner-1", "Владелец", CancellationToken.None);
        var afterDeactivate = await service.GetAsync(created.CreatedId.Value, CancellationToken.None);
        Assert.False(afterDeactivate!.IsVisible);

        await service.ActivateAsync(created.CreatedId.Value, "owner-1", "Владелец", CancellationToken.None);
        var afterActivate = await service.GetAsync(created.CreatedId.Value, CancellationToken.None);
        Assert.True(afterActivate!.IsVisible);
    }

    private static async Task<(int CollectionId, int ProductId)> SeedCollectionAndProductAsync()
    {
        await using var db = TestDbContextFactory.Create();

        var collection = new Collection("Подборка", 0);
        var category = new Category(Slug.Create("coll-cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("coll-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("coll-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-COLL",
            "Кратко", "<p>Полно</p>", 10000, 3);

        db.Collections.Add(collection);
        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);

        return (collection.Id, product.Id);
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
