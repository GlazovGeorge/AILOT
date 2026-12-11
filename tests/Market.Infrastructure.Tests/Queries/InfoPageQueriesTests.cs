using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class InfoPageQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetActiveAsync_InactivePage_ReturnsNull()
    {
        var slug = await SeedPageAsync(isActive: false);

        await using var db = TestDbContextFactory.Create();
        var queries = new InfoPageQueries(db);

        Assert.Null(await queries.GetActiveAsync(slug, CancellationToken.None));
    }

    [Fact]
    public async Task GetActiveAsync_ActivePage_ReturnsIt()
    {
        var slug = await SeedPageAsync(isActive: true);

        await using var db = TestDbContextFactory.Create();
        var queries = new InfoPageQueries(db);

        var page = await queries.GetActiveAsync(slug, CancellationToken.None);
        Assert.NotNull(page);
        Assert.Equal(slug, page!.Slug.Value);
    }

    [Fact]
    public async Task GetActiveNavItemsAsync_ExcludesInactivePages()
    {
        var activeSlug = await SeedPageAsync(isActive: true, title: "Активная " + Guid.NewGuid().ToString("N"));
        var inactiveSlug = await SeedPageAsync(isActive: false, title: "Неактивная " + Guid.NewGuid().ToString("N"));

        await using var db = TestDbContextFactory.Create();
        var queries = new InfoPageQueries(db);

        var items = await queries.GetActiveNavItemsAsync(CancellationToken.None);

        Assert.Contains(items, i => i.Slug == activeSlug);
        Assert.DoesNotContain(items, i => i.Slug == inactiveSlug);
    }

    private static async Task<string> SeedPageAsync(bool isActive, string? title = null)
    {
        await using var setup = TestDbContextFactory.Create();

        var slugValue = "info-page-query-" + Guid.NewGuid().ToString("N");
        var page = new InfoPage(Slug.Create(slugValue), title ?? "Страница", "<p>Текст</p>");
        if (!isActive)
        {
            page.Deactivate();
        }

        setup.InfoPages.Add(page);
        await setup.SaveChangesAsync(CancellationToken.None);

        return slugValue;
    }
}
