using Ailot.Domain;

namespace Ailot.Application;

/// <summary>Read side of the solution–problem links.</summary>
public interface IProductProblemQueries
{
    /// <summary>Links of one product: problem, area, wording and metrics.</summary>
    Task<IReadOnlyList<SolutionProblemItem>> GetForProductAsync(int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Products linked to any of the given problem keys, ordered by the number of matched keys —
    /// the read side of matching customer problems to solutions.
    /// </summary>
    Task<IReadOnlyList<ProductProblemMatch>> FindProductsForProblemsAsync(
        IReadOnlyCollection<string> problemKeys, CancellationToken cancellationToken);
}

/// <summary>One solution–problem link for the screens.</summary>
public sealed record SolutionProblemItem(
    int Id,
    string ProblemKey,
    string ProblemName,
    string AreaName,
    string Description,
    IReadOnlyList<ProblemMetric> Metrics);

/// <summary>One matched solution for a set of problem keys.</summary>
public sealed record ProductProblemMatch(
    int ProductId,
    string ProductName,
    string Slug,
    string SellerName,
    IReadOnlyList<string> MatchedKeys,
    int MetricsCount);
