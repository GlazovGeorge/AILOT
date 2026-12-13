namespace Ailot.Application;

/// <summary>
/// Matches the problems of a finished analysis to catalog solutions: each problem is classified into
/// a dictionary key (WI-128) and solutions linked to those keys (WI-129) come back ranked by the
/// number of matches. Problems without a dictionary match are reported honestly, not dropped.
/// </summary>
public interface ISolutionMatchingService
{
    /// <summary>Matches the problems of a finished analysis; throws when the analysis is not finished.</summary>
    Task<SolutionMatchResult> MatchForAnalysisAsync(Guid analysisId, CancellationToken cancellationToken);

    /// <summary>Matches free problem texts directly.</summary>
    Task<SolutionMatchResult> MatchForProblemsAsync(
        IReadOnlyList<string> problemTexts, CancellationToken cancellationToken);
}

/// <summary>One canonical problem matched to a solution.</summary>
public sealed record MatchedProblem(string Key, string Name, string AreaName);

/// <summary>One matched solution with the problems it covers.</summary>
public sealed record SolutionMatchItem(
    int ProductId,
    string ProductName,
    string Slug,
    string SellerName,
    int MetricsCount,
    IReadOnlyList<MatchedProblem> Problems);

/// <summary>A customer problem the dictionary could not bind.</summary>
public sealed record UnmatchedProblem(string Text, string SuggestedText);

/// <summary>Result of the problem-based matching.</summary>
public sealed record SolutionMatchResult(
    IReadOnlyList<SolutionMatchItem> Matches,
    IReadOnlyList<UnmatchedProblem> Unmatched);
