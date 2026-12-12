namespace Ailot.Infrastructure.Analysis;

/// <summary>Limits of the analysis scenario, configuration section <c>Analysis</c>.</summary>
public sealed class AnalysisOptions
{
    /// <summary>How long a finished or failed analysis is kept and served, in days.</summary>
    public int RetentionDays { get; set; } = 7;

    /// <summary>Upper bound of collected source pages for one analysis.</summary>
    public int MaxSources { get; set; } = 8;
}
