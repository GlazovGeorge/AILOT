using System.Text.Json;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Analysis;

/// <summary>
/// The background research operation: collects open sources for the confirmed company, asks the model
/// for the preliminary problems, drops every problem whose links were not collected, and stores the
/// result. Re-running the operation is safe: the session is reset and rewritten, so a repeated run
/// cannot double or keep a stale answer. Any failure becomes the visitor-facing reason of a failed run.
/// </summary>
internal sealed class CompanyAnalysisJobHandler(
    AilotDbContext db,
    IWebSearch search,
    IPageCollector pageCollector,
    ICompanyResearcher researcher,
    IOptions<AnalysisOptions> options,
    ILogger<CompanyAnalysisJobHandler> logger) : IJobHandler
{
    /// <inheritdoc />
    public string Type => CompanyAnalysisService.JobType;

    /// <inheritdoc />
    public string RequiredPermissionKey => ConsolePermissions.Jobs;

    /// <inheritdoc />
    public async Task<string?> RunAsync(
        BackgroundJobRunContext context,
        Func<int, CancellationToken, Task> reportProgressAsync,
        CancellationToken cancellationToken)
    {
        var parameters = JsonSerializer.Deserialize<AnalysisJobParameters>(context.ParametersJson)
            ?? throw new InvalidOperationException("Параметры операции разбора не разобраны.");

        var analysis = await db.CompanyAnalyses
            .FirstOrDefaultAsync(x => x.Id == parameters.AnalysisId, cancellationToken)
            ?? throw new InvalidOperationException("Анализ не найден.");

        if (analysis.ExpiresAtUtc <= DateTime.UtcNow)
        {
            throw new InvalidOperationException("Срок хранения анализа истёк.");
        }

        var company = analysis.ConfirmedCompanyJson is null
            ? null
            : AnalysisJson.Deserialize<ConfirmedCompany>(analysis.ConfirmedCompanyJson);
        if (company is null)
        {
            throw new InvalidOperationException("Компания не подтверждена.");
        }

        try
        {
            analysis.BeginResearch(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            await reportProgressAsync(10, cancellationToken);

            var (pages, snippets) = await CollectSourcesAsync(company, cancellationToken);
            if (pages.Count == 0 && snippets.Count == 0)
            {
                throw new InvalidOperationException("Не удалось собрать источники для разбора компании.");
            }

            await reportProgressAsync(40, cancellationToken);

            var research = await researcher.ResearchAsync(company, pages, snippets, cancellationToken);
            await reportProgressAsync(70, cancellationToken);

            var collectedUrls = pages.Select(page => page.Url)
                .Concat(snippets.Select(snippet => snippet.Url))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var problems = new List<BusinessProblem>();
            foreach (var problem in research.Problems)
            {
                var sources = problem.SourceUrls
                    .Where(collectedUrls.Contains)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (sources.Count > 0)
                {
                    problems.Add(problem with { SourceUrls = sources });
                }
            }

            if (problems.Count == 0)
            {
                throw new InvalidOperationException("Не удалось выделить проблемы по собранным источникам.");
            }

            var result = research with { Problems = problems };
            analysis.Complete(AnalysisJson.Serialize(result), DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            await reportProgressAsync(100, cancellationToken);
            logger.LogInformation(
                "Analysis session {AnalysisId} finished with {Problems} problems from {Sources} sources.",
                analysis.Id, problems.Count, collectedUrls.Count);
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var message = exception is InvalidOperationException
                ? exception.Message
                : "Не удалось выполнить разбор. Попробуйте ещё раз.";
            await FailAsync(parameters.AnalysisId, message, cancellationToken);
            throw;
        }
    }

    private async Task<(List<CollectedPage> Pages, List<WebSearchResult> Snippets)> CollectSourcesAsync(
        ConfirmedCompany company, CancellationToken cancellationToken)
    {
        var pages = new List<CollectedPage>();
        var snippets = new List<WebSearchResult>();
        var maxSources = options.Value.MaxSources;

        if (!string.IsNullOrWhiteSpace(company.SiteUrl) &&
            Uri.TryCreate(company.SiteUrl, UriKind.Absolute, out var siteUri))
        {
            var page = await pageCollector.FetchAsync(siteUri, cancellationToken);
            if (page is not null)
            {
                pages.Add(page);
            }
        }

        if (!search.IsConfigured)
        {
            return (pages, snippets);
        }

        var queries = new List<string> { $"{company.DisplayName} отзывы" };
        if (!string.IsNullOrWhiteSpace(company.City))
        {
            queries.Add($"{company.DisplayName} {company.City} отзывы");
        }

        foreach (var query in queries)
        {
            var found = await search.SearchAsync(query, maxSources, cancellationToken);
            snippets.AddRange(found);
        }

        snippets = snippets
            .DistinctBy(snippet => snippet.Url, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var snippet in snippets)
        {
            if (pages.Count >= maxSources)
            {
                break;
            }

            if (!Uri.TryCreate(snippet.Url, UriKind.Absolute, out var pageUri) ||
                pages.Any(known => string.Equals(known.Url, snippet.Url, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var page = await pageCollector.FetchAsync(pageUri, cancellationToken);
            if (page is not null)
            {
                pages.Add(page);
            }
        }

        return (pages, snippets);
    }

    private async Task FailAsync(Guid analysisId, string message, CancellationToken cancellationToken)
    {
        var analysis = await db.CompanyAnalyses
            .FirstOrDefaultAsync(x => x.Id == analysisId, cancellationToken);
        if (analysis is null ||
            analysis.Status is not (CompanyAnalysisStatus.Queued or CompanyAnalysisStatus.Running))
        {
            return;
        }

        var reason = message.Length > CompanyAnalysis.ErrorMaxLength
            ? message[..CompanyAnalysis.ErrorMaxLength]
            : message;
        analysis.Fail(reason, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
    }
}
