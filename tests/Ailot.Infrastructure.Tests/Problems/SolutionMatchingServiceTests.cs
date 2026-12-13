using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ailot.Infrastructure.Tests.Problems;

public class SolutionMatchingServiceTests : InfrastructureTestBase
{
    private const string ManualKey = "manual-order-entry";
    private const string FollowKey = "no-follow-up";

    private static async Task<AilotDbContext> SeedAsync()
    {
        var db = TestDbContextFactory.Create();
        var seller = new Seller(Slug.Create("executor-1"), "Исполнитель", "Описание", "постоплата", "2 дня");
        var category = new Category(Slug.Create("automation"), "Автоматизация", 1);
        var product = new Product(
            Slug.Create("crm-bot"), seller, category,
            "CRM-бот", "SKU-1", "Кратко", "<p>Описание</p>", 100_000, 1);
        var sales = new ProblemArea("Продажи и маркетинг", 10);
        var manual = new ProblemType(sales, ManualKey, "Заявки обрабатываются вручную", "Каноническое описание заявок.", ["Время ответа"]);
        var follow = new ProblemType(sales, FollowKey, "Лиды остывают без дожима", "Каноническое описание дожима.", ["Конверсия лида"]);
        db.AddRange(seller, category, product, sales, manual, follow);
        await db.SaveChangesAsync();

        var links = new[]
        {
            new SolutionProblem(product, manual, "Бот заводит заявки сам.",
                [new ProblemMetric("Время ответа", "4 часа", "5 минут", "лог")]),
            new SolutionProblem(product, follow, "Сценарий дожима.",
                [new ProblemMetric("Конверсия", "2 %", "6 %", "CRM")]),
        };
        db.SolutionProblems.AddRange(links);
        await db.SaveChangesAsync();
        return db;
    }

    private static SolutionMatchingService Create(
        AilotDbContext db,
        ICompanyAnalysisService analyses,
        IProblemClassifier classifier) =>
        new(analyses, classifier, new ProblemCatalogQueries(db), new ProductProblemQueries(db));

    private static FakeClassifier MatchingClassifier() =>
        new(text => text.Contains("заявки", StringComparison.OrdinalIgnoreCase)
            ? new ProblemClassification(1, ManualKey, "Продажи и маркетинг", "канон", true, false)
            : text.Contains("дожим", StringComparison.OrdinalIgnoreCase)
                ? new ProblemClassification(2, FollowKey, "Продажи и маркетинг", "канон", true, false)
                : new ProblemClassification(null, null, null, text, false, false));

    [Fact]
    public async Task MatchForProblemsAsync_RanksByMatchesAndListsUnmatched()
    {
        await using var db = await SeedAsync();
        var service = Create(db, new FakeAnalyses(null), MatchingClassifier());

        var result = await service.MatchForProblemsAsync(
            ["Заявки из почты вручную", "Лиды остывают без дожима", "Уникальное производство деталей"],
            CancellationToken.None);

        var match = Assert.Single(result.Matches);
        Assert.Equal("crm-bot", match.Slug);
        Assert.Equal(2, match.Problems.Count);
        Assert.Equal("Продажи и маркетинг", match.Problems[0].AreaName);
        Assert.Equal(2, match.MetricsCount);
        var unmatched = Assert.Single(result.Unmatched);
        Assert.Contains("Уникальное производство", unmatched.Text);
    }

    [Fact]
    public async Task MatchForProblemsAsync_NoDictionaryMatch_ReturnsOnlyUnmatched()
    {
        await using var db = await SeedAsync();
        var service = Create(db, new FakeAnalyses(null), MatchingClassifier());

        var result = await service.MatchForProblemsAsync(
            ["Совершенно другая тема"], CancellationToken.None);

        Assert.Empty(result.Matches);
        Assert.Single(result.Unmatched);
    }

    [Fact]
    public async Task MatchForProblemsAsync_EmptyList_ReturnsEmpty()
    {
        await using var db = await SeedAsync();
        var service = Create(db, new FakeAnalyses(null), MatchingClassifier());

        var result = await service.MatchForProblemsAsync([], CancellationToken.None);

        Assert.Empty(result.Matches);
        Assert.Empty(result.Unmatched);
    }

    [Fact]
    public async Task MatchForAnalysisAsync_FinishedAnalysis_MatchesProblems()
    {
        await using var db = await SeedAsync();
        var research = new CompanyResearch(
            "Компания продаёт и обслуживает.",
            ["Торговля"],
            [
                new BusinessProblem(
                    "Заявки обрабатываются вручную", "Заявки переносятся руками.",
                    "Источник", ["https://example.com"], 3, 4, "Автоматизация заявок"),
            ]);
        var view = new CompanyAnalysisView(
            Guid.NewGuid(), CompanyAnalysisStatus.Done, 100, "компания", CompanyInputKind.Name,
            [], new ConfirmedCompany("Компания", null, null, null, null, null, null, []),
            research, null);
        var service = Create(db, new FakeAnalyses(view), MatchingClassifier());

        var result = await service.MatchForAnalysisAsync(view.Id, CancellationToken.None);

        var match = Assert.Single(result.Matches);
        Assert.Equal(ManualKey, match.Problems[0].Key);
        Assert.Empty(result.Unmatched);
    }

    [Fact]
    public async Task MatchForAnalysisAsync_UnfinishedAnalysis_Throws()
    {
        await using var db = await SeedAsync();
        var view = new CompanyAnalysisView(
            Guid.NewGuid(), CompanyAnalysisStatus.Running, 40, "компания", CompanyInputKind.Name,
            [], null, null, null);
        var service = Create(db, new FakeAnalyses(view), MatchingClassifier());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.MatchForAnalysisAsync(view.Id, CancellationToken.None));
    }

    private sealed class FakeClassifier(Func<string, ProblemClassification> classify) : IProblemClassifier
    {
        public Task<ProblemClassification> ClassifyAsync(
            string freeText, CancellationToken cancellationToken) =>
            Task.FromResult(classify(freeText));
    }

    private sealed class FakeAnalyses(CompanyAnalysisView? view) : ICompanyAnalysisService
    {
        public Task<CompanyAnalysisView?> GetAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(view);

        public Task<Guid> IdentifyAsync(CompanyInput input, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task ConfirmAsync(Guid id, int candidateIndex, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RetryAsync(Guid id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
