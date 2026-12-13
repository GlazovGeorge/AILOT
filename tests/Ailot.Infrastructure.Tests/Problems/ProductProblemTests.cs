using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Tests.Problems;

public class ProductProblemTests : InfrastructureTestBase
{
    private const string ManualKey = "manual-order-entry";
    private const string FollowKey = "no-follow-up";

    private static async Task<(AilotDbContext Db, Product Product, ProblemType Manual, ProblemType Follow)> SeedAsync()
    {
        var db = TestDbContextFactory.Create();
        var seller = new Seller(Slug.Create("executor-1"), "Исполнитель", "Описание", "постоплата", "2 дня");
        var category = new Category(Slug.Create("automation"), "Автоматизация", 1);
        var product = new Product(
            Slug.Create("crm-bot"), seller, category,
            "CRM-бот", "SKU-1", "Краткое описание", "<p>Описание</p>", 100_000, 1);
        var sales = new ProblemArea("Продажи и маркетинг", 10);
        var manual = new ProblemType(sales, ManualKey, "Заявки обрабатываются вручную",
            "Каноническое описание заявок.", ["Время ответа"]);
        var follow = new ProblemType(sales, FollowKey, "Лиды остывают без дожима",
            "Каноническое описание дожима.", ["Конверсия лида"]);
        db.AddRange(seller, category, product, sales, manual, follow);
        await db.SaveChangesAsync();
        return (db, product, manual, follow);
    }

    private static SolutionProblemDraft Draft(string key, string description) =>
        new(key, description, [new ProblemMetric("Время ответа", "4 часа", "5 минут", "лог обращений")]);

    private static ProductProblemsService CreateService(AilotDbContext db) => new(db);

    [Fact]
    public async Task SetProblemsAsync_StoresLinksAndReadsThemBack()
    {
        var (db, product, manual, _) = await SeedAsync();
        var service = CreateService(db);

        await service.SetProblemsAsync(
            product.Id,
            [
                Draft(manual.Key, "Бот заводит заявки в CRM сам и отвечает мгновенно."),
                Draft(FollowKey, "Сценарий дожима напоминает менеджеру о каждом лиде."),
            ],
            CancellationToken.None);

        var links = await new ProductProblemQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        Assert.Equal(2, links.Count);
        Assert.Equal(ManualKey, links[0].ProblemKey);
        Assert.Equal("Заявки обрабатываются вручную", links[0].ProblemName);
        Assert.Equal("Продажи и маркетинг", links[0].AreaName);
        Assert.Contains("отвечает мгновенно", links[0].Description);
        var metric = Assert.Single(links[0].Metrics);
        Assert.Equal("5 минут", metric.Target);
    }

    [Fact]
    public async Task SetProblemsAsync_SecondCall_ReplacesWithoutDuplicates()
    {
        var (db, product, manual, follow) = await SeedAsync();
        var service = CreateService(db);
        await service.SetProblemsAsync(product.Id, [Draft(manual.Key, "Первое описание")], CancellationToken.None);

        await service.SetProblemsAsync(product.Id, [Draft(follow.Key, "Второе описание")], CancellationToken.None);

        var links = await new ProductProblemQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        var link = Assert.Single(links);
        Assert.Equal(FollowKey, link.ProblemKey);
    }

    [Fact]
    public async Task SetProblemsAsync_UnknownKey_ThrowsAndKeepsExistingLinks()
    {
        var (db, product, manual, _) = await SeedAsync();
        var service = CreateService(db);
        await service.SetProblemsAsync(product.Id, [Draft(manual.Key, "Описание")], CancellationToken.None);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetProblemsAsync(product.Id, [Draft("invented", "Выдуманное")], CancellationToken.None));

        Assert.Contains("invented", exception.Message);
        var links = await new ProductProblemQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        Assert.Equal(ManualKey, Assert.Single(links).ProblemKey);
    }

    [Fact]
    public async Task SetProblemsAsync_MissingProduct_Throws()
    {
        var (db, _, manual, _) = await SeedAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(db).SetProblemsAsync(999_999, [Draft(manual.Key, "Описание")], CancellationToken.None));
    }

    [Fact]
    public async Task FindProductsForProblemsAsync_RanksByMatchedKeys()
    {
        var (db, product, manual, follow) = await SeedAsync();
        var seller = (await db.Sellers.ToListAsync())[0];
        var category = (await db.Categories.ToListAsync())[0];
        var other = new Product(
            Slug.Create("second-solution"), seller, category,
            "Второе решение", "SKU-2", "Кратко", "<p>Описание</p>", 50_000, 1);
        db.Products.Add(other);
        await db.SaveChangesAsync();

        await CreateService(db).SetProblemsAsync(
            product.Id,
            [Draft(manual.Key, "Одно"), Draft(follow.Key, "Два")],
            CancellationToken.None);
        await CreateService(db).SetProblemsAsync(
            other.Id,
            [Draft(follow.Key, "Только дожим")],
            CancellationToken.None);

        var matches = await new ProductProblemQueries(db).FindProductsForProblemsAsync(
            [manual.Key, follow.Key], CancellationToken.None);

        Assert.Equal(2, matches.Count);
        Assert.Equal(product.Id, matches[0].ProductId);
        Assert.Equal(2, matches[0].MatchedKeys.Count);
        Assert.Equal("crm-bot", matches[0].Slug);
        Assert.Equal("Исполнитель", matches[0].SellerName);
        Assert.Equal(other.Id, matches[1].ProductId);
        Assert.Equal(FollowKey, Assert.Single(matches[1].MatchedKeys));
    }

    [Fact]
    public async Task FindProductsForProblemsAsync_InactiveProductIsExcluded()
    {
        var (db, product, manual, _) = await SeedAsync();
        await CreateService(db).SetProblemsAsync(product.Id, [Draft(manual.Key, "Описание")], CancellationToken.None);
        product.Deactivate();
        await db.SaveChangesAsync();

        var matches = await new ProductProblemQueries(db).FindProductsForProblemsAsync(
            [manual.Key], CancellationToken.None);

        Assert.Empty(matches);
    }

    [Fact]
    public async Task FindProductsForProblemsAsync_EmptyKeys_ReturnsEmpty()
    {
        var (db, _, _, _) = await SeedAsync();

        Assert.Empty(await new ProductProblemQueries(db).FindProductsForProblemsAsync(
            [], CancellationToken.None));
    }

    [Fact]
    public async Task SetProblemsAsync_MetricWithoutTarget_IsRejected()
    {
        var (db, product, manual, _) = await SeedAsync();
        var draft = new SolutionProblemDraft(
            manual.Key, "Описание", [new ProblemMetric("Показатель", null, "", "способ")]);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService(db).SetProblemsAsync(product.Id, [draft], CancellationToken.None));
    }

    [Fact]
    public async Task SetProblemsAsync_ActiveProductWithoutMetrics_IsRejected()
    {
        var (db, product, manual, _) = await SeedAsync();
        var draft = new SolutionProblemDraft(manual.Key, "Описание", []);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(db).SetProblemsAsync(product.Id, [draft], CancellationToken.None));

        Assert.Contains("показатель", exception.Message);
        var links = await new ProductProblemQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        Assert.Empty(links);
    }
}
