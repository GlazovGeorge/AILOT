using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Analysis;
using Ailot.Infrastructure.Tests.Persistence;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Analysis;

public class CompanyAnalysisServiceTests : InfrastructureTestBase
{
    private static readonly string CandidatesJson = AnalysisJson.Serialize(new[]
    {
        new CompanyCandidate(
            "ООО «Ромашка»", "https://romashka.ru", "2312000000", "1022300000000",
            "Краснодар", "ул. Красная, 1", "торговля", ["https://romashka.ru"], 80),
    });

    private static CompanyAnalysisService Create(
        AilotDbContext db,
        ICompanyIdentifier identifier,
        IBackgroundJobs jobs,
        int retentionDays = 7)
    {
        return new CompanyAnalysisService(
            db,
            identifier,
            jobs,
            Options.Create(new AnalysisOptions { RetentionDays = retentionDays, MaxSources = 8 }),
            NullLogger<CompanyAnalysisService>.Instance);
    }

    private static ConfirmedCompany Company() => new(
        "ООО «Ромашка»", "https://romashka.ru", "2312000000", "1022300000000",
        "Краснодар", "ул. Красная, 1", "торговля", ["https://romashka.ru"]);

    [Fact]
    public async Task IdentifyAsync_StoresIdentifiedSessionWithCandidates()
    {
        var identifier = new FakeIdentifier(new IdentificationOutcome(
            [new CompanyCandidate(
                "ООО «Ромашка»", "https://romashka.ru", "2312000000", null, "Краснодар",
                "ул. Красная, 1", "торговля", ["https://romashka.ru"], 80)],
            null));
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, identifier, new FakeJobs());

        var id = await service.IdentifyAsync(
            new CompanyInput("ООО «Ромашка»", CompanyInputKind.Name), CancellationToken.None);

        var view = await service.GetAsync(id, CancellationToken.None);
        Assert.NotNull(view);
        Assert.Equal(CompanyAnalysisStatus.Identified, view!.Status);
        Assert.Single(view.Candidates);
        Assert.Null(view.Company);
    }

    [Fact]
    public async Task IdentifyAsync_NoCandidates_ThrowsWithVisitorMessage()
    {
        var identifier = new FakeIdentifier(new IdentificationOutcome([], "Поиск в интернете не настроен."));
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, identifier, new FakeJobs());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.IdentifyAsync(
                new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None));

        Assert.Contains("не настроен", exception.Message);
    }

    [Fact]
    public async Task ConfirmAsync_SavesCompanyQueuesOperationAndKeepsCandidates()
    {
        var jobs = new FakeJobs();
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, new FakeIdentifier(new IdentificationOutcome([], null)), jobs);
        var analysis = new CompanyAnalysis("ООО «Ромашка»", CompanyInputKind.Name, CandidatesJson, DateTime.UtcNow, TimeSpan.FromDays(7));
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();

        await service.ConfirmAsync(analysis.Id, 0, CancellationToken.None);

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Queued, stored.Status);
        Assert.NotNull(stored.ConfirmedCompanyJson);

        var enqueued = Assert.Single(jobs.Enqueued);
        Assert.Equal(CompanyAnalysisService.JobType, enqueued.Type);
        Assert.Equal(CompanyAnalysisService.AnonymousAuthor, enqueued.Author);
        var parameters = Assert.IsType<AnalysisJobParameters>(enqueued.Parameters);
        Assert.Equal(analysis.Id, parameters.AnalysisId);
    }

    [Fact]
    public async Task ConfirmAsync_InvalidCandidateIndex_ThrowsAndDoesNotQueue()
    {
        var jobs = new FakeJobs();
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, new FakeIdentifier(new IdentificationOutcome([], null)), jobs);
        var analysis = new CompanyAnalysis("ООО «Ромашка»", CompanyInputKind.Name, CandidatesJson, DateTime.UtcNow, TimeSpan.FromDays(7));
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.ConfirmAsync(analysis.Id, 5, CancellationToken.None));

        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Identified, stored.Status);
        Assert.Empty(jobs.Enqueued);
    }

    [Fact]
    public async Task RetryAsync_FailedSession_RequeuesAndEnqueues()
    {
        var jobs = new FakeJobs();
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, new FakeIdentifier(new IdentificationOutcome([], null)), jobs);
        var analysis = FailedSession();
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();

        var retried = await service.RetryAsync(analysis.Id, CancellationToken.None);

        Assert.True(retried);
        var stored = await db.CompanyAnalyses.AsNoTracking().SingleAsync(x => x.Id == analysis.Id);
        Assert.Equal(CompanyAnalysisStatus.Queued, stored.Status);
        Assert.Null(stored.Error);
        Assert.Single(jobs.Enqueued);
        Assert.False(await service.RetryAsync(analysis.Id, CancellationToken.None));
    }

    [Fact]
    public async Task RetryAsync_ExpiredSession_ReturnsFalse()
    {
        var jobs = new FakeJobs();
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, new FakeIdentifier(new IdentificationOutcome([], null)), jobs);
        var analysis = FailedSession(createdAt: DateTime.UtcNow.AddDays(-30));
        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync();

        Assert.False(await service.RetryAsync(analysis.Id, CancellationToken.None));
        Assert.Empty(jobs.Enqueued);
    }

    [Fact]
    public async Task GetAsync_ExpiredOrUnknown_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var service = Create(db, new FakeIdentifier(new IdentificationOutcome([], null)), new FakeJobs());
        var expired = new CompanyAnalysis(
            "Ромашка", CompanyInputKind.Name, CandidatesJson, DateTime.UtcNow.AddDays(-30), TimeSpan.FromDays(7));
        db.CompanyAnalyses.Add(expired);
        await db.SaveChangesAsync();

        Assert.Null(await service.GetAsync(expired.Id, CancellationToken.None));
        Assert.Null(await service.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private static CompanyAnalysis FailedSession(DateTime? createdAt = null)
    {
        var analysis = new CompanyAnalysis(
            "ООО «Ромашка»", CompanyInputKind.Name, CandidatesJson,
            createdAt ?? DateTime.UtcNow, TimeSpan.FromDays(7));
        analysis.Confirm(AnalysisJson.Serialize(Company()), DateTime.UtcNow);
        analysis.Queue(DateTime.UtcNow);
        analysis.Start(DateTime.UtcNow);
        analysis.Fail("Шлюз ИИ недоступен.", DateTime.UtcNow);
        return analysis;
    }

    private sealed class FakeIdentifier(IdentificationOutcome outcome) : ICompanyIdentifier
    {
        public Task<IdentificationOutcome> IdentifyAsync(CompanyInput input, CancellationToken cancellationToken) =>
            Task.FromResult(outcome);
    }

    private sealed class FakeJobs : IBackgroundJobs
    {
        public List<(string Type, object Parameters, string Author)> Enqueued { get; } = [];

        public Task<int> EnqueueAsync(
            string type, object parameters, string authorUserId, CancellationToken cancellationToken)
        {
            Enqueued.Add((type, parameters, authorUserId));
            return Task.FromResult(Enqueued.Count);
        }

        public Task<Paged<BackgroundJobItem>> ListAsync(int page, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Paged<BackgroundJobItem>> ListByTypesAsync(
            IReadOnlyCollection<string> types, int page, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<BackgroundJobItem?> GetAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> GetActiveCountForUserAsync(string authorUserId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RetryAsync(int id, string actingUserId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
