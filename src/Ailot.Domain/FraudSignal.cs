namespace Ailot.Domain;

/// <summary>Kind of a fraud signal.</summary>
public enum FraudSignalKind
{
    /// <summary>Накрутка отзывов.</summary>
    ReviewScoring,

    /// <summary>Дубли аккаунтов.</summary>
    AccountDuplicate,

    /// <summary>Аномалии оплат.</summary>
    PaymentAnomaly,
}

/// <summary>State of a fraud signal.</summary>
public enum FraudSignalStatus
{
    /// <summary>Сигнал ждёт разбора.</summary>
    New,

    /// <summary>Нарушение подтверждено.</summary>
    Confirmed,

    /// <summary>Ложное срабатывание.</summary>
    Dismissed,

    /// <summary>Субъект заблокирован.</summary>
    Blocked,
}

/// <summary>
/// Fraud signal of the platform: a suspicious review score, a duplicate account or a payment anomaly.
/// The signal is reviewed by the operator and leads to the confirmation, the dismissal or the block of
/// the subject; the resolver rules are platform settings.
/// </summary>
public sealed class FraudSignal
{
    /// <summary>Width of the <c>Subject</c> column.</summary>
    public const int SubjectMaxLength = 300;

    /// <summary>Width of the <c>Details</c> column.</summary>
    public const int DetailsMaxLength = 1000;

    private FraudSignal()
    {
    }

    /// <summary>Registers a new fraud signal.</summary>
    public FraudSignal(FraudSignalKind kind, string subject, int riskScore, string details, DateTime createdAtUtc)
    {
        if (riskScore is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(riskScore), "Risk score must be between 0 and 100.");
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new ArgumentException("Signal subject cannot be empty.", nameof(subject));
        }

        if (subject.Length > SubjectMaxLength)
        {
            throw new ArgumentException($"Signal subject cannot be longer than {SubjectMaxLength} characters.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(details))
        {
            throw new ArgumentException("Signal details cannot be empty.", nameof(details));
        }

        if (details.Length > DetailsMaxLength)
        {
            throw new ArgumentException($"Signal details cannot be longer than {DetailsMaxLength} characters.", nameof(details));
        }

        Id = Guid.NewGuid();
        Kind = kind;
        Subject = subject.Trim();
        RiskScore = riskScore;
        Details = details.Trim();
        Status = FraudSignalStatus.New;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Kind of the signal.</summary>
    public FraudSignalKind Kind { get; private set; }

    /// <summary>Who the signal is about.</summary>
    public string Subject { get; private set; } = string.Empty;

    /// <summary>Risk score from 0 to 100.</summary>
    public int RiskScore { get; private set; }

    /// <summary>What exactly was noticed.</summary>
    public string Details { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public FraudSignalStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the review, UTC.</summary>
    public DateTime? ReviewedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Confirms the violation.</summary>
    public void Confirm(DateTime reviewedAtUtc)
    {
        TransitionTo(FraudSignalStatus.Confirmed);
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>Marks the signal as a false positive.</summary>
    public void Dismiss(DateTime reviewedAtUtc)
    {
        TransitionTo(FraudSignalStatus.Dismissed);
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>Blocks the subject of the signal.</summary>
    public void Block(DateTime reviewedAtUtc)
    {
        TransitionTo(FraudSignalStatus.Blocked);
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>Human label of the signal kind.</summary>
    public static string KindLabel(FraudSignalKind kind) => kind switch
    {
        FraudSignalKind.ReviewScoring => "накрутка отзывов",
        FraudSignalKind.AccountDuplicate => "дубли аккаунтов",
        FraudSignalKind.PaymentAnomaly => "аномалия оплат",
        _ => string.Empty,
    };

    /// <summary>Human label of the signal state.</summary>
    public static string StatusLabel(FraudSignalStatus status) => status switch
    {
        FraudSignalStatus.Confirmed => "подтверждён",
        FraudSignalStatus.Dismissed => "ложное срабатывание",
        FraudSignalStatus.Blocked => "субъект заблокирован",
        _ => "новый",
    };

    private void TransitionTo(FraudSignalStatus status)
    {
        if (Status != FraudSignalStatus.New)
        {
            throw new InvalidOperationException($"Only a new signal can be reviewed; the signal is {Status}.");
        }

        Status = status;
    }
}
