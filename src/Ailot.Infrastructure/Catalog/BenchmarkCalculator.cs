namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Aggregated benchmarks of the platform: the prices, the terms and the KPI by the classes of the
/// solutions. The groups below the minimum sample are suppressed, so a benchmark never reveals a single
/// customer deal.
/// </summary>
public static class BenchmarkCalculator
{
    /// <summary>Aggregated metric of one class.</summary>
    /// <param name="Title">Title of the metric.</param>
    /// <param name="Unit">Unit of the metric.</param>
    /// <param name="Value">Aggregated value.</param>
    /// <param name="Sample">Size of the sample.</param>
    /// <param name="Suppressed">True when the sample is below the minimum.</param>
    public sealed record Metric(string Title, string Unit, decimal Value, int Sample, bool Suppressed);

    /// <summary>Median of the values; zero for the empty list.</summary>
    public static decimal Median(IReadOnlyList<decimal> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            return 0;
        }

        var sorted = values.OrderBy(value => value).ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 0
            ? (sorted[middle - 1] + sorted[middle]) / 2
            : sorted[middle];
    }

    /// <summary>Builds the aggregated metric; the groups below the minimum sample are suppressed.</summary>
    public static Metric Build(string title, string unit, IReadOnlyList<decimal> values, int minSample)
    {
        var sample = values.Count;
        if (sample == 0)
        {
            return new Metric(title, unit, 0, 0, Suppressed: true);
        }

        var value = Median(values);
        return new Metric(title, unit, value, sample, Suppressed: sample < minSample);
    }

    /// <summary>Difference of the platform value against the market value in percent.</summary>
    public static int DeltaPercent(decimal platform, decimal market)
    {
        if (market == 0)
        {
            return 0;
        }

        return (int)Math.Round((platform - market) * 100 / market);
    }
}
