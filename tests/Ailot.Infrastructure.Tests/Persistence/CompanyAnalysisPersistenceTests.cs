using System.Text.Json.Nodes;
using Ailot.Domain;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Tests.Persistence;

public class CompanyAnalysisPersistenceTests : InfrastructureTestBase
{
    private const string CandidatesJson = """{"candidates":[{"displayName":"ООО «Ромашка»","inn":"2312000000"}]}""";
    private const string CompanyJson = """{"displayName":"ООО «Ромашка»","inn":"2312000000","city":"Краснодар"}""";
    private const string ResultJson =
        """{"summary":"Розничная торговля","activities":["торговля"],"problems":[{"title":"Нет сайта","risk":3,"impact":4}]}""";

    private static DateTime UtcNow() => new(2026, 12, 11, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Constructor_SetsIdentifiedStateAndPublicIdentifier()
    {
        var createdAt = UtcNow();

        var analysis = new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, CandidatesJson, createdAt, TimeSpan.FromDays(7));

        Assert.NotEqual(Guid.Empty, analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Identified, analysis.Status);
        Assert.Equal(0, analysis.Progress);
        Assert.Equal(createdAt, analysis.CreatedAtUtc);
        Assert.Equal(createdAt, analysis.UpdatedAtUtc);
        Assert.Equal(createdAt.AddDays(7), analysis.ExpiresAtUtc);
        Assert.Null(analysis.ConfirmedCompanyJson);
        Assert.Null(analysis.ResultJson);
        Assert.Null(analysis.Error);
    }

    [Fact]
    public async Task SaveAndReload_KeepsAllThreeJsonDocuments()
    {
        var analysis = new CompanyAnalysis(
            "ООО «Ромашка»", CompanyInputKind.Name, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));
        analysis.Confirm(CompanyJson, UtcNow());
        analysis.Queue(UtcNow());
        analysis.Start(UtcNow());
        analysis.ReportProgress(40, UtcNow());
        analysis.Complete(ResultJson, UtcNow());

        await using (var db = TestDbContextFactory.Create())
        {
            db.CompanyAnalyses.Add(analysis);
            await db.SaveChangesAsync();
        }

        await using var verify = TestDbContextFactory.Create();
        var stored = await verify.CompanyAnalyses.SingleAsync(x => x.Id == analysis.Id);

        // jsonb normalizes whitespace and key order, so the documents are compared as JSON nodes,
        // not as text: the contract is "the same document", not "the same bytes".
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(CandidatesJson), JsonNode.Parse(stored.CandidatesJson)));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(CompanyJson), JsonNode.Parse(stored.ConfirmedCompanyJson!)));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(ResultJson), JsonNode.Parse(stored.ResultJson!)));
        Assert.Equal(CompanyAnalysisStatus.Done, stored.Status);
        Assert.Equal(100, stored.Progress);
    }

    [Fact]
    public async Task StateMachine_HappyPath_IsPersisted()
    {
        var analysis = new CompanyAnalysis(
            "2312000000", CompanyInputKind.Inn, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));

        analysis.Confirm(CompanyJson, UtcNow());
        analysis.Queue(UtcNow());
        analysis.Start(UtcNow());
        analysis.ReportProgress(150, UtcNow());

        Assert.Equal(CompanyAnalysisStatus.Running, analysis.Status);
        Assert.Equal(100, analysis.Progress);

        analysis.Complete(ResultJson, UtcNow());

        await using var db = TestDbContextFactory.Create();
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();

        await using var verify = TestDbContextFactory.Create();
        var stored = await verify.CompanyAnalyses.SingleAsync(x => x.Id == analysis.Id);

        Assert.Equal(CompanyAnalysisStatus.Done, stored.Status);
        Assert.Equal(100, stored.Progress);
        Assert.Null(stored.Error);
    }

    [Fact]
    public async Task FailThenRetry_ClearsResultAndError()
    {
        var analysis = new CompanyAnalysis(
            "ООО «Ромашка»", CompanyInputKind.Name, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));
        analysis.Confirm(CompanyJson, UtcNow());
        analysis.Queue(UtcNow());
        analysis.Start(UtcNow());
        analysis.Fail("Не удалось выполнить разбор, повторите.", UtcNow());

        Assert.Equal(CompanyAnalysisStatus.Failed, analysis.Status);
        Assert.NotNull(analysis.Error);

        analysis.Retry(UtcNow());

        Assert.Equal(CompanyAnalysisStatus.Queued, analysis.Status);
        Assert.Null(analysis.Error);
        Assert.Null(analysis.ResultJson);
        Assert.Equal(0, analysis.Progress);

        await using var db = TestDbContextFactory.Create();
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();
    }

    [Fact]
    public void WrongState_Throws()
    {
        var analysis = new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));

        Assert.Throws<InvalidOperationException>(() => analysis.Complete(ResultJson, UtcNow()));
        Assert.Throws<InvalidOperationException>(() => analysis.Retry(UtcNow()));
    }

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentException>(() => new CompanyAnalysis(
            "   ", CompanyInputKind.Name, CandidatesJson, UtcNow(), TimeSpan.FromDays(7)));
        Assert.Throws<ArgumentException>(() => new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, "  ", UtcNow(), TimeSpan.FromDays(7)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, CandidatesJson, UtcNow(), TimeSpan.Zero));

        var analysis = new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));
        Assert.Throws<ArgumentException>(() => analysis.Confirm(" ", UtcNow()));
        Assert.Throws<ArgumentException>(() => analysis.Fail(new string('x', CompanyAnalysis.ErrorMaxLength + 1), UtcNow()));
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentException>(() => new CompanyAnalysis(
            null!, CompanyInputKind.Name, CandidatesJson, UtcNow(), TimeSpan.FromDays(7)));
        Assert.Throws<ArgumentException>(() => new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, null!, UtcNow(), TimeSpan.FromDays(7)));

        var analysis = new CompanyAnalysis(
            "romashka.ru", CompanyInputKind.Site, CandidatesJson, UtcNow(), TimeSpan.FromDays(7));
        analysis.Confirm(CompanyJson, UtcNow());
        analysis.Queue(UtcNow());
        analysis.Start(UtcNow());
        Assert.Throws<ArgumentException>(() => analysis.Fail(null!, UtcNow()));
    }
}
