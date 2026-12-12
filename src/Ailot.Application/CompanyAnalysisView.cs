using Ailot.Domain;

namespace Ailot.Application;

/// <summary>Everything the analysis screens need about one session in a single read.</summary>
/// <param name="Id">Public session identifier.</param>
/// <param name="Status">Current state.</param>
/// <param name="Progress">Background progress, 0–100.</param>
/// <param name="InputText">What the visitor typed.</param>
/// <param name="InputKind">How the input was recognized.</param>
/// <param name="Candidates">Candidates found for the input.</param>
/// <param name="Company">The company the visitor confirmed, if confirmed.</param>
/// <param name="Result">The research result, when the state is <see cref="CompanyAnalysisStatus.Done"/>.</param>
/// <param name="Error">Reason shown to the visitor when the session failed.</param>
public sealed record CompanyAnalysisView(
    Guid Id,
    CompanyAnalysisStatus Status,
    int Progress,
    string InputText,
    CompanyInputKind InputKind,
    IReadOnlyList<CompanyCandidate> Candidates,
    ConfirmedCompany? Company,
    CompanyResearch? Result,
    string? Error);
