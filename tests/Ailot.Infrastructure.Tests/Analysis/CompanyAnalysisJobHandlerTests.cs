using System.Text.Json;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Analysis;
using Ailot.Infrastructure.Tests.Persistence;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Analysis;

public class CompanyAnalysisJobHandlerTests : InfrastructureTestBase
{
    private const string SiteUrl = "https://romashka.ru/";
    private const string ReviewUrl = "https://reviews.example/romashka";

    private static CompanyAnalysisJobHandler Create(
        AilotDbContext db,
        IWebSearch search,
        IPageCollector pages,
        ICompanyResearcher researcher,
        int maxSources = 8)
    {
        return new CompanyAnalysisJobHandler(
            db,
            search,
            pages,
            researcher,
            Options.Create(new AnalysisOptions { RetentionDays = 7, MaxSources = maxSources }),
            NullLogger<CompanyAnalysisJobHandler>.Instance);
    }

    private static ConfirmedCompany Company() => new(
        "ООО «Ромашка»", "https://romashka.ru", "2312000000", null, "Краснодар",
        "ул. Красная, 1", "торговля", [ReviewUrl]);

    private static CompanyResearch Research(string sourceUrl = ReviewUrl) => new(
        "Розничный магазин с доставкой.",
        ["розничная торговля"],
        [
            new BusinessProblem(
                "Медленная доставка", "Доставка занимает слишком много времени",
                "В отзывах покупатели жалуются на сроки", [sourceUrl, "https://invented.example/"],
                4, 5, "Автоматизация логистики"),
        ]);

    private static async Task<CompanyAnalysis> SeedQueuedAsync(AilotDbContext db, DateTime? createdAt = null)
    {
        var analysis = new CompanyAnalysis(
            "ООО «Ромашка»", CompanyInputKind.Name, "[]",
            createdAt ?? DateTime.UtcNow, TimeSpan.FromDays(7));
        analysis.Confirm(AnalysisJson.Serialize(Company()), DateTime.UtcNow);
        analysis.Queue(DateTime.UtcNow);
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();
        return analysis;
    }

    private static (BackgroundJobRunContext Context, List<int> Progress) RunContext(CompanyAnalysis analysis)
    {
        var parameters = JsonSerializer.Serialize(new AnalysisJobParameters(analysis.Id));
        return (new BackgroundJobRunContext(1, parameters, CompanyAnalysisService.AnonymousAuthor), []);
    }

    private static Func<int, CancellationToken, Task> Reporter(List<int> progress) =>
        (value, _) =>
        {
            progress.Add(value);
            return Task.CompletedTask;
        };

    [Fact]
    public async Task RunAsync_CollectsResearchesAndCompletes()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db);
        var search = new FakeSearch(
            true,
            new WebSearchResult(ReviewUrl, "Отзывы о Ромашке", "медленная доставка"));
        var pages = new FakePages(new Dictionary<string, CollectedPage>
        {
            [SiteUrl] = new(SiteUrl, "Ромашка — магазин", "розничная торговля"),
            [ReviewUrl] = new(ReviewUrl, "Отзывы", "покупатели жалуются на доставку"),
        });
        var researcher = new FakeResearcher(() => Task.FromResult(Research()));
        var handler = Create(db, search, pages, researcher);
        var (context, progress) = RunContext(analysis);

        var resultFile = await handler.RunAsync(context, Reporter(progress), CancellationToken.None);

        Assert.Null(resultFile);
        Assert.Equal(new[] { 10, 40, 70, 100 }, progress);
        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Done, stored.Status);
        Assert.Equal(100, stored.Progress);
        var research = AnalysisJson.Deserialize<CompanyResearch>(stored.ResultJson!);
        var problem = Assert.Single(research.Problems);
        Assert.Equal(new[] { ReviewUrl }, problem.SourceUrls);
    }

    [Fact]
    public async Task RunAsync_SecondRun_DoesNotDoubleTheResult()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db);
        var search = new FakeSearch(true, new WebSearchResult(ReviewUrl, "Отзывы", "текст"));
        var pages = new FakePages(new Dictionary<string, CollectedPage>
        {
            [SiteUrl] = new(SiteUrl, "Ромашка", "торговля"),
            [ReviewUrl] = new(ReviewUrl, "Отзывы", "отзывы клиентов"),
        });
        var handler = Create(db, search, pages, new FakeResearcher(() => Task.FromResult(Research())));
        var (context, progress) = RunContext(analysis);

        await handler.RunAsync(context, Reporter(progress), CancellationToken.None);
        await handler.RunAsync(context, Reporter([]), CancellationToken.None);

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Done, stored.Status);
        var research = AnalysisJson.Deserialize<CompanyResearch>(stored.ResultJson!);
        Assert.Single(research.Problems);
    }

    [Fact]
    public async Task RunAsync_ResearcherFails_SessionFailedWithMessageAndThrows()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db);
        var pages = new FakePages(new Dictionary<string, CollectedPage>
        {
            [SiteUrl] = new(SiteUrl, "Ромашка", "торговля"),
        });
        var researcher = new FakeResearcher(
            () => Task.FromException<CompanyResearch>(new InvalidOperationException("Модель вернула пустой ответ.")));
        var handler = Create(db, new FakeSearch(false), pages, researcher);
        var (context, progress) = RunContext(analysis);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.RunAsync(context, Reporter(progress), CancellationToken.None));

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Failed, stored.Status);
        Assert.Contains("пустой ответ", stored.Error);
    }

    [Fact]
    public async Task RunAsync_NoSourcesAtAll_FailsWithClearMessage()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db);
        var handler = Create(db, new FakeSearch(false), new FakePages(new Dictionary<string, CollectedPage>()),
            new FakeResearcher(() => Task.FromResult(Research())));
        var (context, progress) = RunContext(analysis);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.RunAsync(context, Reporter(progress), CancellationToken.None));

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Failed, stored.Status);
        Assert.Contains("собрать источники", stored.Error);
    }

    [Fact]
    public async Task RunAsync_AllProblemLinksForeign_FailsWithoutResult()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db);
        var pages = new FakePages(new Dictionary<string, CollectedPage>
        {
            [SiteUrl] = new(SiteUrl, "Ромашка", "торговля"),
        });
        var researcher = new FakeResearcher(() => Task.FromResult(Research("https://invented.example/")));
        var handler = Create(db, new FakeSearch(false), pages, researcher);
        var (context, progress) = RunContext(analysis);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.RunAsync(context, Reporter(progress), CancellationToken.None));

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Failed, stored.Status);
        Assert.Contains("проблемы", stored.Error);
        Assert.Null(stored.ResultJson);
    }

    [Fact]
    public async Task RunAsync_UnknownAnalysis_Throws()
    {
        await using var db = TestDbContextFactory.Create();
        var handler = Create(db, new FakeSearch(false), new FakePages(new Dictionary<string, CollectedPage>()),
            new FakeResearcher(() => Task.FromResult(Research())));
        var context = new BackgroundJobRunContext(
            1, JsonSerializer.Serialize(new AnalysisJobParameters(Guid.NewGuid())), "anonymous");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.RunAsync(context, Reporter([]), CancellationToken.None));
    }

    [Fact]
    public async Task RunAsync_ExpiredAnalysis_Throws()
    {
        await using var db = TestDbContextFactory.Create();
        var analysis = await SeedQueuedAsync(db, DateTime.UtcNow.AddDays(-30));
        var handler = Create(db, new FakeSearch(false), new FakePages(new Dictionary<string, CollectedPage>()),
            new FakeResearcher(() => Task.FromResult(Research())));
        var (context, progress) = RunContext(analysis);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.RunAsync(context, Reporter(progress), CancellationToken.None));
    }

    private sealed class FakeSearch(bool isConfigured, params WebSearchResult[] results) : IWebSearch
    {
        public bool IsConfigured => isConfigured;

        public Task<IReadOnlyList<WebSearchResult>> SearchAsync(
            string query, int maxResults, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<WebSearchResult>>(results.Take(maxResults).ToList());
    }

    private sealed class FakePages(Dictionary<string, CollectedPage> pages) : IPageCollector
    {
        public Task<CollectedPage?> FetchAsync(Uri url, CancellationToken cancellationToken) =>
            Task.FromResult(pages.GetValueOrDefault(url.ToString()));
    }

    private sealed class FakeResearcher(Func<Task<CompanyResearch>> factory) : ICompanyResearcher
    {
        public Task<CompanyResearch> ResearchAsync(
            ConfirmedCompany company,
            IReadOnlyList<CollectedPage> pages,
            IReadOnlyList<WebSearchResult> snippets,
            CancellationToken cancellationToken) => factory();
    }
}
