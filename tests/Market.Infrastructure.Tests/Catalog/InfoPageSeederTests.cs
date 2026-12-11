using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Infrastructure.Tests.Catalog;

public class InfoPageSeederTests : InfrastructureTestBase
{
    [Fact]
    public async Task SeedAsync_NoPages_CreatesFourActiveStarterPages()
    {
        await using var db = TestDbContextFactory.Create();
        await using var provider = BuildProvider(db);

        await InfoPageSeeder.SeedAsync(provider, CancellationToken.None);

        var slugs = await db.InfoPages.AsNoTracking().Where(p => p.IsActive).Select(p => p.Slug.Value).ToListAsync();
        Assert.Equal(4, slugs.Count);
        Assert.All(StarterPages.All, slug => Assert.Contains(slug, slugs));

        var faq = await db.InfoPages.AsNoTracking().SingleAsync(p => p.Slug == Slug.Create(StarterPages.Faq));
        Assert.Contains("<details>", faq.Content);
        Assert.Contains("<summary>", faq.Content);
    }

    [Fact]
    public async Task SeedAsync_AnyPageExists_DoesNothing()
    {
        await using var db = TestDbContextFactory.Create();
        db.InfoPages.Add(new InfoPage(Slug.Create("owner-page"), "Своя страница", "<p>Текст</p>"));
        await db.SaveChangesAsync();
        await using var provider = BuildProvider(db);

        await InfoPageSeeder.SeedAsync(provider, CancellationToken.None);

        Assert.Equal(1, await db.InfoPages.CountAsync());
    }

    private static ServiceProvider BuildProvider(Market.Infrastructure.Persistence.MarketDbContext db)
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddSingleton<IInfoPageAdminService>(sp => new InfoPageAdminService(sp.GetRequiredService<Market.Infrastructure.Persistence.MarketDbContext>(), new NoOpCacheInvalidator()));
        services.AddSingleton<Microsoft.Extensions.Logging.ILoggerFactory>(NullLoggerFactory.Instance);
        return services.BuildServiceProvider();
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
