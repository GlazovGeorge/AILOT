namespace Ailot.Domain;

/// <summary>State of the express audit of a solution.</summary>
public enum SolutionAuditStatus
{
    /// <summary>Аудит заказан и ждёт исполнителя.</summary>
    Requested,

    /// <summary>Аудит взят в работу.</summary>
    InProgress,

    /// <summary>Аудит завершён, отчёт сформирован.</summary>
    Completed,
}

/// <summary>
/// Paid express audit of a solution: the platform checks the data protection (152-ФЗ), the access
/// rules and the leak risks by a checklist and attaches the report to the solution. The audit is an
/// extra revenue line and a trust guarantee of the marketplace; the checklist and the price are
/// platform settings.
/// </summary>
public sealed class SolutionAudit
{
    /// <summary>Width of the <c>Findings</c> column.</summary>
    public const int FindingsMaxLength = 4000;

    /// <summary>Width of the <c>Report</c> column.</summary>
    public const int ReportMaxLength = 8000;

    private SolutionAudit()
    {
    }

    /// <summary>Creates the audit request.</summary>
    public SolutionAudit(int productId, int sellerId, long priceKopecks, DateTime orderedAtUtc)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Audit must belong to a solution.", nameof(productId));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks), "Audit price cannot be negative.");
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        SellerId = sellerId;
        PriceKopecks = priceKopecks;
        Status = SolutionAuditStatus.Requested;
        OrderedAtUtc = orderedAtUtc;
        UpdatedAtUtc = orderedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Solution the audit is about.</summary>
    public int ProductId { get; private set; }

    /// <summary>Seller of the solution.</summary>
    public int SellerId { get; private set; }

    /// <summary>Price of the audit in kopecks.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Current state.</summary>
    public SolutionAuditStatus Status { get; private set; }

    /// <summary>Moment the audit was ordered, UTC.</summary>
    public DateTime OrderedAtUtc { get; private set; }

    /// <summary>Moment the audit was taken into work, UTC.</summary>
    public DateTime? StartedAtUtc { get; private set; }

    /// <summary>Moment the audit was completed, UTC.</summary>
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>Score of the audit, percent.</summary>
    public int? ScorePercent { get; private set; }

    /// <summary>Checklist findings of the audit.</summary>
    public string? Findings { get; private set; }

    /// <summary>Conclusion of the audit report.</summary>
    public string? Report { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Takes the audit into work.</summary>
    public void Start(DateTime updatedAtUtc)
    {
        if (Status != SolutionAuditStatus.Requested)
        {
            throw new InvalidOperationException($"Only a requested audit can start; the audit is {Status}.");
        }

        Status = SolutionAuditStatus.InProgress;
        StartedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Completes the audit with the checklist findings, the score and the report.</summary>
    public void Complete(int scorePercent, string findings, string report, DateTime updatedAtUtc)
    {
        if (Status != SolutionAuditStatus.InProgress)
        {
            throw new InvalidOperationException($"Only an audit in work can be completed; the audit is {Status}.");
        }

        if (scorePercent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(scorePercent), "Audit score must be between 0 and 100.");
        }

        if (string.IsNullOrWhiteSpace(findings))
        {
            throw new ArgumentException("Audit findings cannot be empty.", nameof(findings));
        }

        if (findings.Length > FindingsMaxLength)
        {
            throw new ArgumentException($"Audit findings cannot be longer than {FindingsMaxLength} characters.", nameof(findings));
        }

        if (string.IsNullOrWhiteSpace(report))
        {
            throw new ArgumentException("Audit report cannot be empty.", nameof(report));
        }

        if (report.Length > ReportMaxLength)
        {
            throw new ArgumentException($"Audit report cannot be longer than {ReportMaxLength} characters.", nameof(report));
        }

        ScorePercent = scorePercent;
        Findings = findings.Trim();
        Report = report.Trim();
        Status = SolutionAuditStatus.Completed;
        CompletedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of an audit state.</summary>
    public static string StatusLabel(SolutionAuditStatus status) => status switch
    {
        SolutionAuditStatus.Requested => "заказан",
        SolutionAuditStatus.InProgress => "в работе",
        SolutionAuditStatus.Completed => "завершён",
        _ => string.Empty,
    };
}
