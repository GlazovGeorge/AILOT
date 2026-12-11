using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class PromotionAdminServiceTests : InfrastructureTestBase
{
    private static readonly DateTime FromUtc = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ToUtc = new(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateAsync_ValidData_CreatesPromotion()
    {
        var (sellerUserId, _) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var input = new PromotionInput("Летняя распродажа", FromUtc, ToUtc, DiscountType.Percent, 10);
        var result = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(sellerUserId, result.CreatedId!.Value, CancellationToken.None);
        Assert.Equal("Летняя распродажа", details!.Name);
        Assert.True(details.IsActive);
    }

    [Fact]
    public async Task CreateAsync_ToBeforeFrom_ReturnsFailure()
    {
        var (sellerUserId, _) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var input = new PromotionInput("Акция", ToUtc, FromUtc, DiscountType.Percent, 10);
        var result = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task GetAsync_PromotionOfAnotherSeller_ReturnsNull()
    {
        var (sellerUserId, _) = await SeedSellerAndProductAsync();
        var otherSellerUserId = "seller-other-" + Guid.NewGuid().ToString("N");

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Percent, 10);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        Assert.Null(await service.GetAsync(otherSellerUserId, created.CreatedId!.Value, CancellationToken.None));
    }

    [Fact]
    public async Task AddProductAsync_OwnProduct_AddsToPromotion()
    {
        var (sellerUserId, productId) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Percent, 10);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        var result = await service.AddProductAsync(
            sellerUserId, created.CreatedId!.Value, productId, sellerUserId, "Продавец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.Single(details!.Products);
    }

    // Чужой товар в акцию — отклонён, не 500-я ошибка.
    [Fact]
    public async Task AddProductAsync_ForeignProduct_ReturnsFailure()
    {
        var (sellerUserId, _) = await SeedSellerAndProductAsync();
        var (_, foreignProductId) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Percent, 10);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        var result = await service.AddProductAsync(
            sellerUserId, created.CreatedId!.Value, foreignProductId, sellerUserId, "Продавец", CancellationToken.None);

        Assert.False(result.Succeeded);
        var details = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.Empty(details!.Products);
    }

    // Сумма скидки не меньше цены товара — отклонена понятным сообщением, товар в акцию не попал.
    [Fact]
    public async Task AddProductAsync_DiscountNotBelowPrice_ReturnsFailure()
    {
        var (sellerUserId, productId) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Amount, 10000);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        var result = await service.AddProductAsync(
            sellerUserId, created.CreatedId!.Value, productId, sellerUserId, "Продавец", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Contains("бесплатным"));
        var details = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.Empty(details!.Products);
    }

    [Fact]
    public async Task RemoveProductAsync_Existing_RemovesFromPromotion()
    {
        var (sellerUserId, productId) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Percent, 10);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);
        await service.AddProductAsync(sellerUserId, created.CreatedId!.Value, productId, sellerUserId, "Продавец", CancellationToken.None);
        var item = (await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None))!.Products.Single();

        var result = await service.RemoveProductAsync(
            sellerUserId, created.CreatedId.Value, item.Id, sellerUserId, "Продавец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.Empty(details!.Products);
    }

    [Fact]
    public async Task DeactivateThenActivateAsync_TogglesIsActive()
    {
        var (sellerUserId, _) = await SeedSellerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new PromotionAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var input = new PromotionInput("Акция", FromUtc, ToUtc, DiscountType.Percent, 10);
        var created = await service.CreateAsync(sellerUserId, input, sellerUserId, "Продавец", CancellationToken.None);

        await service.DeactivateAsync(sellerUserId, created.CreatedId!.Value, sellerUserId, "Продавец", CancellationToken.None);
        var afterDeactivate = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.False(afterDeactivate!.IsActive);

        await service.ActivateAsync(sellerUserId, created.CreatedId.Value, sellerUserId, "Продавец", CancellationToken.None);
        var afterActivate = await service.GetAsync(sellerUserId, created.CreatedId.Value, CancellationToken.None);
        Assert.True(afterActivate!.IsActive);
    }

    private static async Task<(string SellerUserId, int ProductId)> SeedSellerAndProductAsync()
    {
        await using var db = TestDbContextFactory.Create();

        var category = new Category(Slug.Create("promo-cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var sellerUserId = "seller-" + Guid.NewGuid().ToString("N");
        var seller = Seller.Register(
            Slug.Create("promo-seller-" + Guid.NewGuid().ToString("N")), "Продавец акций", "Описание", sellerUserId);
        var product = new Product(
            Slug.Create("promo-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар со скидкой",
            "SKU-PROMO", "Кратко", "<p>Полно</p>", 10000, 3);

        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);

        return (sellerUserId, product.Id);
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
