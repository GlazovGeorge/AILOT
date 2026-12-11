namespace Ailot.Application;

/// <summary>Result of the identification step: candidates or a reason shown to the visitor.</summary>
/// <param name="Candidates">Candidates in the order they should be offered.</param>
/// <param name="ErrorMessage">
/// Why nothing was found, or why the source is not configured; <c>null</c> when candidates are present.
/// </param>
public sealed record IdentificationOutcome(
    IReadOnlyList<CompanyCandidate> Candidates,
    string? ErrorMessage);
