using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class PromoQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetActiveBannersAsync_ExpiredSchedule_ExcludesBanner()
    {
        var now = DateTime.UtcNow;
        await SeedBannerAsync("Истёк", showFromUtc: now.AddDays(-10), showToUtc: now.AddDays(-1));

        await using var db = TestDbContextFactory.Create();
        var result = await new PromoQueries(db).GetActiveBannersAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetActiveBannersAsync_WithinScheduleAndVisible_IncludesBanner()
    {
        var now = DateTime.UtcNow;
        await SeedBannerAsync("Активен", showFromUtc: now.AddDays(-1), showToUtc: now.AddDays(1));

        await using var db = TestDbContextFactory.Create();
        var result = await new PromoQueries(db).GetActiveBannersAsync(CancellationToken.None);

        Assert.Single(result);
        Assert.Equal("Активен", result[0].Title);
    }

    [Fact]
    public async Task GetActiveBannersAsync_Deactivated_ExcludesBanner()
    {
        await using (var setup = TestDbContextFactory.Create())
        {
            var banner = new Banner("Выключен", string.Empty, "b/img.webp", "Alt", string.Empty, false, null, null, 0);
            banner.Deactivate();
            setup.Banners.Add(banner);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var result = await new PromoQueries(db).GetActiveBannersAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetVisibleCollectionsAsync_UnpublishedProduct_ExcludedFromCollection()
    {
        await using var db = TestDbContextFactory.Create();

        var collection = new Collection("Подборка", 0);
        var category = new Category(Slug.Create("promo-cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("promo-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
        var published = new Product(
            Slug.Create("promo-published-" + Guid.NewGuid().ToString("N")), seller, category, "Опубликован", "SKU-PUB",
            "Кратко", "<p>Полно</p>", 10000, 3);
        var unpublished = new Product(
            Slug.Create("promo-unpublished-" + Guid.NewGuid().ToString("N")), seller, category, "Скрыт", "SKU-HID",
            "Кратко", "<p>Полно</p>", 10000, 3);
        unpublished.Deactivate();

        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.AddRange(published, unpublished);
        db.Collections.Add(collection);
        await db.SaveChangesAsync(CancellationToken.None);

        collection.AddProduct(published);
        collection.AddProduct(unpublished);
        await db.SaveChangesAsync(CancellationToken.None);

        await using var readDb = TestDbContextFactory.Create();
        var result = await new PromoQueries(readDb).GetVisibleCollectionsAsync(CancellationToken.None);

        var homeCollection = Assert.Single(result);
        var product = Assert.Single(homeCollection.Products);
        Assert.Equal("Опубликован", product.Name);
    }

    [Fact]
    public async Task GetVisibleCollectionsAsync_InvisibleCollection_ExcludedEntirely()
    {
        await using var db = TestDbContextFactory.Create();
        var collection = new Collection("Скрытая подборка", 0);
        collection.Deactivate();
        db.Collections.Add(collection);
        await db.SaveChangesAsync(CancellationToken.None);

        await using var readDb = TestDbContextFactory.Create();
        var result = await new PromoQueries(readDb).GetVisibleCollectionsAsync(CancellationToken.None);

        Assert.Empty(result);
    }

    private static async Task SeedBannerAsync(string title, DateTime? showFromUtc, DateTime? showToUtc)
    {
        await using var db = TestDbContextFactory.Create();
        db.Banners.Add(new Banner(title, string.Empty, "b/img.webp", "Alt", string.Empty, false, showFromUtc, showToUtc, 0));
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
