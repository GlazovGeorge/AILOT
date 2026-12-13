namespace Ailot.Application;

/// <summary>
/// Classifies the executor's free-text problem into a catalog area and a canonical problem and
/// proposes the catalog wording. Never invents: the answer refers only to dictionary entries.
/// </summary>
public interface IProblemClassifier
{
    /// <summary>Classifies one free-text problem of the executor.</summary>
    Task<ProblemClassification> ClassifyAsync(string freeText, CancellationToken cancellationToken);
}

/// <summary>
/// Result of the classification. <see cref="IsDictionaryMatch"/> — the text is tied to a canonical
/// problem; <see cref="ModelGenerated"/> — the suggested wording was written by the model, otherwise
/// the canonical dictionary description is used. Without a match the text stays honest and unbound.
/// </summary>
public sealed record ProblemClassification(
    int? ProblemTypeId,
    string? ProblemKey,
    string? AreaName,
    string SuggestedText,
    bool IsDictionaryMatch,
    bool ModelGenerated);
