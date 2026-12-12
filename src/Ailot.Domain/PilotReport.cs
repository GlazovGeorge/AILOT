namespace Ailot.Domain;

/// <summary>
/// Post-pilot report: the outcome of a confirmed pilot with the baseline, the KPI, the conclusion and
/// both signatures. The report is published automatically to the profile of the executor and into the
/// confirmed case, so the reputation of the executor is built from documents, not from words.
/// </summary>
public sealed class PilotReport
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Baseline</c> column.</summary>
    public const int BaselineMaxLength = 1000;

    /// <summary>Width of the <c>Kpi</c> column.</summary>
    public const int KpiMaxLength = 300;

    /// <summary>Width of the <c>Conclusion</c> column.</summary>
    public const int ConclusionMaxLength = 2000;

    private PilotReport()
    {
    }

    /// <summary>Creates the published report of a confirmed pilot.</summary>
    public PilotReport(
        Guid pilotId,
        string title,
        string baseline,
        string kpi,
        string conclusion,
        DateTime customerSignedAtUtc,
        DateTime executorSignedAtUtc,
        Guid? confirmedCaseId,
        DateTime publishedAtUtc)
    {
        if (pilotId == Guid.Empty)
        {
            throw new ArgumentException("Report must belong to a pilot.", nameof(pilotId));
        }

        if (Require(title, TitleMaxLength, nameof(title)) == false)
        {
            throw new ArgumentException("Report title cannot be empty.", nameof(title));
        }

        if (Require(kpi, KpiMaxLength, nameof(kpi)) == false)
        {
            throw new ArgumentException("Report KPI cannot be empty.", nameof(kpi));
        }

        if (Require(conclusion, ConclusionMaxLength, nameof(conclusion)) == false)
        {
            throw new ArgumentException("Report conclusion cannot be empty.", nameof(conclusion));
        }

        if (baseline.Length > BaselineMaxLength)
        {
            throw new ArgumentException($"Report baseline cannot be longer than {BaselineMaxLength} characters.", nameof(baseline));
        }

        Id = Guid.NewGuid();
        PilotId = pilotId;
        Title = title.Trim();
        Baseline = baseline.Trim();
        Kpi = kpi.Trim();
        Conclusion = conclusion.Trim();
        CustomerSignedAtUtc = customerSignedAtUtc;
        ExecutorSignedAtUtc = executorSignedAtUtc;
        ConfirmedCaseId = confirmedCaseId;
        PublishedAtUtc = publishedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pilot the report is about.</summary>
    public Guid PilotId { get; private set; }

    /// <summary>Title of the pilot.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Metrics measured before the pilot.</summary>
    public string Baseline { get; private set; } = string.Empty;

    /// <summary>Agreed KPI of the pilot.</summary>
    public string Kpi { get; private set; } = string.Empty;

    /// <summary>Conclusion of the report: what was reached and where it was published.</summary>
    public string Conclusion { get; private set; } = string.Empty;

    /// <summary>Moment the customer signed, UTC.</summary>
    public DateTime CustomerSignedAtUtc { get; private set; }

    /// <summary>Moment the executor signed, UTC.</summary>
    public DateTime ExecutorSignedAtUtc { get; private set; }

    /// <summary>Confirmed case the report was published into, if the case exists.</summary>
    public Guid? ConfirmedCaseId { get; private set; }

    /// <summary>Moment the report was published, UTC.</summary>
    public DateTime PublishedAtUtc { get; private set; }

    private static bool Require(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"Value cannot be longer than {maxLength} characters.", parameterName);
        }

        return true;
    }
}
