using System.Text.Json;
using Ailot.Application;
using Ailot.Domain;

namespace Ailot.Web.Pages.Cabinet.Products;

/// <summary>
/// State of the executor's problem drafts for the problems screen: JSON round-trip for TempData and
/// the survey rows parsing. Plain and separately tested — the page model itself stays thin.
/// </summary>
public static class ProblemDraftState
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<SolutionProblemDraft> drafts) =>
        JsonSerializer.Serialize(drafts, Options);

    public static List<SolutionProblemDraft> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<SolutionProblemDraft>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            // A broken TempData blob is a lost draft, not a crash of the whole page.
            return [];
        }
    }

    /// <summary>
    /// Pairs the four survey rows into metrics. A row with neither indicator nor target is skipped;
    /// a row with only one of them is kept — the caller shows the error and the row is not lost.
    /// </summary>
    public static List<ProblemMetric> ParseMetrics(
        string?[] indicators, string?[] baselines, string?[] targets, string?[] measurements)
    {
        var rows = Math.Min(
            indicators.Length, Math.Min(baselines.Length, Math.Min(targets.Length, measurements.Length)));
        var metrics = new List<ProblemMetric>(rows);
        for (var index = 0; index < rows; index++)
        {
            var indicator = indicators[index]?.Trim() ?? string.Empty;
            var target = targets[index]?.Trim() ?? string.Empty;
            var baseline = NullIfEmpty(baselines[index]);
            var measurement = measurements[index]?.Trim() ?? string.Empty;
            if (indicator.Length == 0 && target.Length == 0 && baseline is null && measurement.Length == 0)
            {
                continue;
            }

            metrics.Add(new ProblemMetric(indicator, baseline, target, measurement));
        }

        return metrics;
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
