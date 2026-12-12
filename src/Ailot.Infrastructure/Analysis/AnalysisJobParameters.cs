namespace Ailot.Infrastructure.Analysis;

/// <summary>
/// Parameters of the background analysis operation: only the session identifier, no personal data and
/// no source text, so the queue row can be read by the console without exposing the visitor's input.
/// </summary>
/// <param name="AnalysisId">Public identifier of the analysis session.</param>
public sealed record AnalysisJobParameters(Guid AnalysisId);
