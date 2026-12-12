using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Analysis;

/// <summary>
/// The public analysis scenario over the stored sessions: identify and store candidates, confirm one and
/// queue the research operation, requeue a failed session, and read the state for the screens. The
/// long-running part itself lives in <see cref="CompanyAnalysisJobHandler"/>.
/// </summary>
internal sealed class CompanyAnalysisService(
    AilotDbContext db,
    ICompanyIdentifier identifier,
    IBackgroundJobs jobs,
    IOptions<AnalysisOptions> options,
    ILogger<CompanyAnalysisService> logger) : ICompanyAnalysisService
{
    /// <summary>Type of the background operation that performs the research.</summary>
    public const string JobType = "company.analysis";

    /// <summary>
    /// Author of the operation. A public visitor has no account; the value is named here, not guessed,
    /// and the console shows such operations as anonymous ones.
    /// </summary>
    public const string AnonymousAuthor = "anonymous";

    /// <inheritdoc />
    public async Task<Guid> IdentifyAsync(CompanyInput input, CancellationToken cancellationToken)
    {
        var outcome = await identifier.IdentifyAsync(input, cancellationToken);
        if (outcome.Candidates.Count == 0)
        {
            throw new InvalidOperationException(
                outcome.ErrorMessage ?? "Не нашли компанию. Уточните название или введите ИНН.");
        }

        var createdAt = DateTime.UtcNow;
        var analysis = new CompanyAnalysis(
            input.Text,
            input.Kind,
            AnalysisJson.Serialize(outcome.Candidates),
            createdAt,
            TimeSpan.FromDays(options.Value.RetentionDays));

        db.CompanyAnalyses.Add(analysis);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Analysis session {AnalysisId} identified with {Count} candidates.", analysis.Id, outcome.Candidates.Count);
        return analysis.Id;
    }

    /// <inheritdoc />
    public async Task ConfirmAsync(Guid id, int candidateIndex, CancellationToken cancellationToken)
    {
        var analysis = await db.CompanyAnalyses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new InvalidOperationException("Анализ не найден.");

        if (analysis.ExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("Срок хранения анализа истёк.");
        }

        var candidates = AnalysisJson.Deserialize<List<CompanyCandidate>>(analysis.CandidatesJson);
        if (candidateIndex < 0 || candidateIndex >= candidates.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(candidateIndex), "Выбранного кандидата нет в списке найденных компаний.");
        }

        var candidate = candidates[candidateIndex];
        var company = new ConfirmedCompany(
            candidate.DisplayName,
            candidate.SiteUrl,
            candidate.Inn,
            candidate.Ogrn,
            candidate.City,
            candidate.Address,
            candidate.Activity,
            candidate.SourceUrls);

        var now = DateTime.UtcNow;
        analysis.Confirm(AnalysisJson.Serialize(company), now);
        analysis.Queue(now);
        await db.SaveChangesAsync(cancellationToken);
        await jobs.EnqueueAsync(JobType, new AnalysisJobParameters(analysis.Id), AnonymousAuthor, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> RetryAsync(Guid id, CancellationToken cancellationToken)
    {
        var analysis = await db.CompanyAnalyses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (analysis is null || analysis.ExpiresAtUtc <= DateTime.UtcNow ||
            analysis.Status != CompanyAnalysisStatus.Failed)
        {
            return false;
        }

        analysis.Retry(DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        await jobs.EnqueueAsync(JobType, new AnalysisJobParameters(analysis.Id), AnonymousAuthor, cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<CompanyAnalysisView?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var analysis = await db.CompanyAnalyses.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (analysis is null || analysis.ExpiresAtUtc <= DateTime.UtcNow)
        {
            return null;
        }

        var candidates = AnalysisJson.Deserialize<List<CompanyCandidate>>(analysis.CandidatesJson);
        var company = analysis.ConfirmedCompanyJson is null
            ? null
            : AnalysisJson.Deserialize<ConfirmedCompany>(analysis.ConfirmedCompanyJson);
        var result = analysis.ResultJson is null
            ? null
            : AnalysisJson.Deserialize<CompanyResearch>(analysis.ResultJson);

        return new CompanyAnalysisView(
            analysis.Id,
            analysis.Status,
            analysis.Progress,
            analysis.InputText,
            analysis.InputKind,
            candidates,
            company,
            result,
            analysis.Error);
    }
}
