using Ailot.Application;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Matches customer problems to catalog solutions. Every problem is classified in parallel with a
/// bounded number of model calls, so a long report does not serialize into a long page load; the
/// key set then goes to the link queries (WI-129).
/// </summary>
internal sealed class SolutionMatchingService(
    ICompanyAnalysisService analyses,
    IProblemClassifier classifier,
    IProblemCatalogQueries catalog,
    IProductProblemQueries productProblems) : ISolutionMatchingService
{
    private const int MaxConcurrentClassifications = 3;

    /// <inheritdoc />
    public async Task<SolutionMatchResult> MatchForAnalysisAsync(
        Guid analysisId, CancellationToken cancellationToken)
    {
        var view = await analyses.GetAsync(analysisId, cancellationToken)
            ?? throw new InvalidOperationException("Анализ не найден.");

        var result = view.Result
            ?? throw new InvalidOperationException("Разбор ещё не завершён — подбор появится после него.");

        var texts = result.Problems
            .Select(problem => problem.Title + ". " + problem.Description)
            .ToList();

        return await MatchForProblemsAsync(texts, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<SolutionMatchResult> MatchForProblemsAsync(
        IReadOnlyList<string> problemTexts, CancellationToken cancellationToken)
    {
        if (problemTexts.Count == 0)
        {
            return new SolutionMatchResult([], []);
        }

        var problems = await catalog.GetProblemsAsync(onlyActive: true, cancellationToken);
        var namesByKey = problems.ToDictionary(
            problem => problem.Key,
            problem => new MatchedProblem(problem.Key, problem.Name, problem.AreaName),
            StringComparer.OrdinalIgnoreCase);

        using var gate = new SemaphoreSlim(MaxConcurrentClassifications);
        var classificationTasks = problemTexts.Select(async text =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                return (Text: text, Classification: await classifier.ClassifyAsync(text, cancellationToken));
            }
            finally
            {
                gate.Release();
            }
        });
        var classified = await Task.WhenAll(classificationTasks);

        var keys = new List<string>();
        var unmatched = new List<UnmatchedProblem>();
        foreach (var item in classified)
        {
            var key = item.Classification.ProblemKey;
            if (item.Classification.IsDictionaryMatch &&
                key is not null &&
                namesByKey.ContainsKey(key) &&
                !keys.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                keys.Add(key);
            }
            else
            {
                unmatched.Add(new UnmatchedProblem(item.Text, item.Classification.SuggestedText));
            }
        }

        if (keys.Count == 0)
        {
            return new SolutionMatchResult([], unmatched);
        }

        var found = await productProblems.FindProductsForProblemsAsync(keys, cancellationToken);
        var matches = found
            .Select(match => new SolutionMatchItem(
                match.ProductId,
                match.ProductName,
                match.Slug,
                match.SellerName,
                match.MetricsCount,
                match.MatchedKeys.Select(matchedKey => namesByKey[matchedKey]).ToList()))
            .ToList();

        return new SolutionMatchResult(matches, unmatched);
    }
}
