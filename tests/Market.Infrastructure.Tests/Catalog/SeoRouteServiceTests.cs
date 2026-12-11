using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class SeoRouteServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_NothingStored_ReturnsAllKnownRoutesEmpty()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new SeoRouteService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var rows = await service.ListAsync(CancellationToken.None);

        Assert.Equal(SeoRoute.KnownRoutes, rows.Select(r => r.Route).ToList());
    }

    [Fact]
    public async Task UpdateAsync_FirstThenSecondSave_UpsertsSingleRow()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new SeoRouteService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var first = await service.UpdateAsync("/catalog", new SeoInput("Каталог <b>техники</b>", null, "Описание"), "user-1", "Тест", CancellationToken.None);
        var second = await service.UpdateAsync("/catalog", new SeoInput("Каталог техники — 2", "H1", null), "user-1", "Тест", CancellationToken.None);

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        var stored = await service.GetAsync("/catalog", CancellationToken.None);
        Assert.Equal(new SeoFields("Каталог техники — 2", "H1", string.Empty), stored);
        Assert.Equal(1, db.SeoRoutes.Count(r => r.Route == "/catalog"));
    }

    [Fact]
    public async Task UpdateAsync_UnknownRoute_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new SeoRouteService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.UpdateAsync("/cabinet", new SeoInput("x", null, null), "user-1", "Тест", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(SeoFields.Empty, await service.GetAsync("/cabinet", CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_TitleOverLimit_ReturnsFailureNamingField()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new SeoRouteService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.UpdateAsync(
            "/sellers", new SeoInput(new string('а', SeoFields.MaxTitleLength + 1), null, null), "user-1", "Тест", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Contains("Title"));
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
