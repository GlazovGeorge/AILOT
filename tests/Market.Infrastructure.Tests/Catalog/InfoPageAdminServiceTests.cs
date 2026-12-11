using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class InfoPageAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task CreateAsync_ValidData_CreatesActivePageWithSanitizedContent()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());

        var slug = "info-page-" + Guid.NewGuid().ToString("N");
        var result = await service.CreateAsync(
            "О компании", slug, "<p>Текст</p><script>alert(1)</script>", true, CancellationToken.None);

        Assert.True(result.Succeeded);
        var created = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.NotNull(created);
        Assert.True(created!.IsActive);
        Assert.DoesNotContain("script", created.ContentHtml);
        Assert.Contains("<p>Текст</p>", created.ContentHtml);
    }

    [Fact]
    public async Task CreateAsync_EmptyTitle_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());

        var result = await service.CreateAsync(
            "  ", "info-page-" + Guid.NewGuid().ToString("N"), "текст", true, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task CreateAsync_DuplicateSlug_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());

        var slug = "info-page-dup-" + Guid.NewGuid().ToString("N");
        var first = await service.CreateAsync("Первая", slug, "текст", true, CancellationToken.None);
        Assert.True(first.Succeeded);

        var second = await service.CreateAsync("Вторая", slug, "текст", true, CancellationToken.None);
        Assert.False(second.Succeeded);
    }

    // SEO-поля живут отдельно от содержимого: правка через свой метод, теги вырезаны, токен строки тот же.
    [Fact]
    public async Task UpdateSeoAsync_ValidFields_StoresStrippedValues()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());
        var created = await service.CreateAsync(
            "О компании", "info-seo-" + Guid.NewGuid().ToString("N"), "<p>Текст</p>", true, CancellationToken.None);
        var page = await service.GetAsync(created.CreatedId!.Value, CancellationToken.None);

        var result = await service.UpdateSeoAsync(
            page!.Id, new Market.Application.SeoInput("О <i>нас</i>", null, "Описание"), page.RowVersion, CancellationToken.None);

        Assert.True(result.Succeeded);
        var updated = await service.GetAsync(page.Id, CancellationToken.None);
        Assert.Equal("О нас", updated!.SeoTitle);
        Assert.Equal(string.Empty, updated.SeoH1);
        Assert.Equal("Описание", updated.SeoDescription);
    }

    [Fact]
    public async Task UpdateSeoAsync_StaleRowVersion_ReturnsConflict()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());
        var created = await service.CreateAsync(
            "Доставка", "info-seo-" + Guid.NewGuid().ToString("N"), "<p>Текст</p>", true, CancellationToken.None);
        var page = await service.GetAsync(created.CreatedId!.Value, CancellationToken.None);

        var result = await service.UpdateSeoAsync(
            page!.Id, new Market.Application.SeoInput("Заголовок", null, null), page.RowVersion + 1, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.True(result.Conflict);
    }

    [Fact]
    public async Task UpdateAsync_Deactivate_ClearsIsActive()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());

        var created = await service.CreateAsync(
            "Черновик", "info-page-" + Guid.NewGuid().ToString("N"), "текст", true, CancellationToken.None);
        var page = await service.GetAsync(created.CreatedId!.Value, CancellationToken.None);

        var result = await service.UpdateAsync(
            page!.Id, page.Title, page.Slug, page.ContentHtml, isActive: false, page.RowVersion, CancellationToken.None);

        Assert.True(result.Succeeded);
        var updated = await service.GetAsync(page.Id, CancellationToken.None);
        Assert.False(updated!.IsActive);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReturnsConflict()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new InfoPageAdminService(db, new NoOpCacheInvalidator());

        var created = await service.CreateAsync(
            "Исходно", "info-page-" + Guid.NewGuid().ToString("N"), "текст", true, CancellationToken.None);
        var page = await service.GetAsync(created.CreatedId!.Value, CancellationToken.None);

        // Первое сохранение реальным (свежим) токеном — проходит и продвигает xmin.
        var firstUpdate = await service.UpdateAsync(
            page!.Id, "Первое изменение", page.Slug, page.ContentHtml, true, page.RowVersion, CancellationToken.None);
        Assert.True(firstUpdate.Succeeded);

        // Повтор тем же (уже устаревшим) токеном — конфликт, не тихая перезапись.
        var staleUpdate = await service.UpdateAsync(
            page.Id, "Второе изменение", page.Slug, page.ContentHtml, true, page.RowVersion, CancellationToken.None);

        Assert.False(staleUpdate.Succeeded);
        Assert.True(staleUpdate.Conflict);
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
