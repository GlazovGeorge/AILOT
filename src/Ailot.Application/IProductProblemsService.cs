using Ailot.Domain;

namespace Ailot.Application;

/// <summary>
/// Replaces the whole set of a product's solution–problem links by the executor's drafts. The write
/// side of the executor problem screen: every confirmed problem becomes one link with its wording
/// and the surveyed metrics.
/// </summary>
public interface IProductProblemsService
{
    /// <summary>Replaces the links of the product; unknown problem keys are rejected as one clear error.</summary>
    Task SetProblemsAsync(int productId, IReadOnlyList<SolutionProblemDraft> drafts, CancellationToken cancellationToken);
}

/// <summary>One confirmed problem of the executor: dictionary key, catalog wording and surveyed metrics.</summary>
public sealed record SolutionProblemDraft(
    string ProblemKey,
    string Description,
    IReadOnlyList<ProblemMetric> Metrics);
