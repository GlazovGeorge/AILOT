using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Catalog;

public class BannerAdminServiceTests : InfrastructureTestBase
{
    // 1x1 прозрачный PNG — минимальный настоящий файл изображения, который ImageMagick
    // распознаёт и перекодирует; без него CreateAsync/UpdateAsync не проходят обработку файла.
    private static readonly byte[] TestImageBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private readonly string _imagesRoot = Path.Combine(Path.GetTempPath(), "market2-banner-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task CreateAsync_ValidData_CreatesVisibleBanner()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var input = new BannerInput("Заголовок", "Подзаголовок", "Alt", string.Empty, false, null, null);
        var result = await service.CreateAsync(input, TestImageBytes, "logo.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var item = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.NotNull(item);
        Assert.True(item!.IsVisible);
        Assert.False(string.IsNullOrEmpty(item.ImagePath));
    }

    [Fact]
    public async Task CreateAsync_ExternalLinkNotHttp_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        // Симулирует прямой POST в обход выпадающего списка консоли — так в форму никогда не
        // попадёт javascript:, но проверка сервиса должна отклонить его в любом случае.
        var input = new BannerInput("Заголовок", "Sub", "Alt", "javascript:alert(1)", true, null, null);
        var result = await service.CreateAsync(input, TestImageBytes, "logo.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_InternalLinkNotFromAllowedPrefix_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var input = new BannerInput("Заголовок", "Sub", "Alt", "javascript:alert(1)", false, null, null);
        var result = await service.CreateAsync(input, TestImageBytes, "logo.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_ValidInternalCategoryLink_Succeeds()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var input = new BannerInput("Заголовок", "Sub", "Alt", "/category/tools", false, null, null);
        var result = await service.CreateAsync(input, TestImageBytes, "logo.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task MoveUpAsync_SecondBanner_SwapsOrderWithFirst()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        var input = new BannerInput("Баннер", string.Empty, "Alt", string.Empty, false, null, null);

        var first = await service.CreateAsync(input, TestImageBytes, "a.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);
        var second = await service.CreateAsync(input, TestImageBytes, "b.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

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
        var service = CreateService(db);
        var input = new BannerInput("Баннер", string.Empty, "Alt", string.Empty, false, null, null);
        var created = await service.CreateAsync(input, TestImageBytes, "a.png", _imagesRoot, "owner-1", "Владелец", CancellationToken.None);

        await service.DeactivateAsync(created.CreatedId!.Value, "owner-1", "Владелец", CancellationToken.None);
        var afterDeactivate = await service.GetAsync(created.CreatedId.Value, CancellationToken.None);
        Assert.False(afterDeactivate!.IsVisible);

        await service.ActivateAsync(created.CreatedId.Value, "owner-1", "Владелец", CancellationToken.None);
        var afterActivate = await service.GetAsync(created.CreatedId.Value, CancellationToken.None);
        Assert.True(afterActivate!.IsVisible);
    }

    private static BannerAdminService CreateService(MarketDbContext db) =>
        new(db, new ImageProcessor(Options.Create(new ImageProcessingOptions())), new NoOpCacheInvalidator(), Options.Create(new ImageProcessingOptions()), new NoOpAuditLog());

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
