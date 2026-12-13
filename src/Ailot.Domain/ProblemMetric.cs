namespace Ailot.Domain;

/// <summary>
/// One expected improvement of a solution for a problem: which indicator changes, from what baseline
/// to what target, and how the change is measured. The indicator and the target are required — a
/// metric without them is not a promise, and a solution card without metrics is not published.
/// </summary>
public sealed record ProblemMetric(string Indicator, string? Baseline, string Target, string Measurement);
