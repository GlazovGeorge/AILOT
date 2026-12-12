namespace Ailot.Domain;

/// <summary>State of an arbitrator in the pool.</summary>
public enum ArbitratorStatus
{
    /// <summary>Арбитр принимает споры.</summary>
    Active,

    /// <summary>Арбитр временно не принимает споры.</summary>
    Suspended,
}

/// <summary>State of the dispute passed to an arbitrator.</summary>
public enum DisputeArbitrationStatus
{
    /// <summary>Спор назначен арбитру, решение не вынесено.</summary>
    Assigned,

    /// <summary>Арбитр вынес решение.</summary>
    Decided,
}

/// <summary>Side the arbitrator decided for.</summary>
public enum ArbitrationVerdict
{
    /// <summary>В пользу заказчика: деньги возвращаются.</summary>
    Customer,

    /// <summary>В пользу исполнителя: деньги выплачиваются.</summary>
    Executor,
}

/// <summary>
/// Independent arbitrator of the platform: a certified mediator for disputes about the KPI. The card
/// shows the specialization and the public statistics of decisions.
/// </summary>
public sealed class Arbitrator
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Specialization</c> column.</summary>
    public const int SpecializationMaxLength = 300;

    private Arbitrator()
    {
    }

    /// <summary>Adds an arbitrator to the pool.</summary>
    public Arbitrator(string name, string specialization, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Arbitrator name cannot be empty.", nameof(name));
        }

        if (name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Arbitrator name cannot be longer than {NameMaxLength} characters.", nameof(name));
        }

        if (specialization.Length > SpecializationMaxLength)
        {
            throw new ArgumentException($"Specialization cannot be longer than {SpecializationMaxLength} characters.", nameof(specialization));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Specialization = specialization.Trim();
        Status = ArbitratorStatus.Active;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Full name of the arbitrator.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>What the arbitrator specializes in.</summary>
    public string Specialization { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public ArbitratorStatus Status { get; private set; }

    /// <summary>Number of disputes decided.</summary>
    public int CasesHandled { get; private set; }

    /// <summary>Decisions in favour of the customer.</summary>
    public int DecisionsForCustomer { get; private set; }

    /// <summary>Decisions in favour of the executor.</summary>
    public int DecisionsForExecutor { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>True when the arbitrator accepts new disputes.</summary>
    public bool IsAvailable => Status == ArbitratorStatus.Active;

    /// <summary>Suspends or resumes the arbitrator.</summary>
    public void SetStatus(ArbitratorStatus status) => Status = status;

    /// <summary>Registers the decision of the arbitrator in the public statistics.</summary>
    public void RegisterDecision(ArbitrationVerdict verdict)
    {
        CasesHandled++;
        if (verdict == ArbitrationVerdict.Customer)
        {
            DecisionsForCustomer++;
        }
        else
        {
            DecisionsForExecutor++;
        }
    }
}

/// <summary>
/// One dispute passed to an arbitrator: which escrow, which arbitrator, the verdict and the comment.
/// The dispute is closed by the decision of the arbitrator; the operator executes the money movement.
/// </summary>
public sealed class DisputeArbitration
{
    /// <summary>Width of the <c>Comment</c> column.</summary>
    public const int CommentMaxLength = 1000;

    private DisputeArbitration()
    {
    }

    /// <summary>Assigns the dispute of the escrow to the arbitrator.</summary>
    public DisputeArbitration(Guid escrowId, Guid arbitratorId, DateTime assignedAtUtc)
    {
        if (escrowId == Guid.Empty)
        {
            throw new ArgumentException("Dispute must reference an escrow.", nameof(escrowId));
        }

        if (arbitratorId == Guid.Empty)
        {
            throw new ArgumentException("Dispute must reference an arbitrator.", nameof(arbitratorId));
        }

        Id = Guid.NewGuid();
        EscrowId = escrowId;
        ArbitratorId = arbitratorId;
        Status = DisputeArbitrationStatus.Assigned;
        AssignedAtUtc = assignedAtUtc;
        UpdatedAtUtc = assignedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Escrow in dispute.</summary>
    public Guid EscrowId { get; private set; }

    /// <summary>Arbitrator of the dispute.</summary>
    public Guid ArbitratorId { get; private set; }

    /// <summary>Current state.</summary>
    public DisputeArbitrationStatus Status { get; private set; }

    /// <summary>Verdict of the arbitrator, if decided.</summary>
    public ArbitrationVerdict? Verdict { get; private set; }

    /// <summary>Comment of the arbitrator.</summary>
    public string? Comment { get; private set; }

    /// <summary>Moment the dispute was assigned, UTC.</summary>
    public DateTime AssignedAtUtc { get; private set; }

    /// <summary>Moment the verdict was made, UTC.</summary>
    public DateTime? DecidedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Closes the dispute by the decision of the arbitrator.</summary>
    public void Decide(ArbitrationVerdict verdict, string comment, DateTime decidedAtUtc)
    {
        if (Status == DisputeArbitrationStatus.Decided)
        {
            throw new InvalidOperationException("The dispute is already decided.");
        }

        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new ArgumentException("Decision comment cannot be empty.", nameof(comment));
        }

        if (comment.Length > CommentMaxLength)
        {
            throw new ArgumentException($"Decision comment cannot be longer than {CommentMaxLength} characters.", nameof(comment));
        }

        Verdict = verdict;
        Comment = comment.Trim();
        Status = DisputeArbitrationStatus.Decided;
        DecidedAtUtc = decidedAtUtc;
        UpdatedAtUtc = decidedAtUtc;
    }

    /// <summary>Human label of the verdict.</summary>
    public static string VerdictLabel(ArbitrationVerdict verdict) => verdict switch
    {
        ArbitrationVerdict.Customer => "в пользу заказчика",
        ArbitrationVerdict.Executor => "в пользу исполнителя",
        _ => string.Empty,
    };
}
