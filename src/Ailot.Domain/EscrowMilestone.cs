namespace Ailot.Domain;

/// <summary>State of one milestone of an escrow.</summary>
public enum EscrowMilestoneStatus
{
    /// <summary>The milestone is planned but its money is not available yet.</summary>
    Pending,

    /// <summary>The milestone is unlocked: the work of the milestone is accepted, the money can be paid.</summary>
    Unlocked,

    /// <summary>The milestone is paid out separately.</summary>
    Paid,
}

/// <summary>
/// One milestone of an escrow: the money of a pilot is split into parts (start, demo, KPI), each part is
/// unlocked and paid separately. The identifier is a random GUID generated in the constructor.
/// </summary>
public sealed class EscrowMilestone
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 100;

    private EscrowMilestone()
    {
    }

    /// <summary>Creates a pending milestone of the escrow.</summary>
    internal EscrowMilestone(Guid escrowId, int sequence, string title, long amountKopecks)
    {
        if (escrowId == Guid.Empty)
        {
            throw new ArgumentException("Milestone must belong to an escrow.", nameof(escrowId));
        }

        if (sequence <= 0)
        {
            throw new ArgumentException("Milestone sequence starts from one.", nameof(sequence));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Milestone title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Milestone title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentException("Milestone amount must be positive.", nameof(amountKopecks));
        }

        Id = Guid.NewGuid();
        EscrowId = escrowId;
        Sequence = sequence;
        Title = title.Trim();
        AmountKopecks = amountKopecks;
        Status = EscrowMilestoneStatus.Pending;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Escrow the milestone belongs to.</summary>
    public Guid EscrowId { get; private set; }

    /// <summary>Order of the milestone in the plan, from one.</summary>
    public int Sequence { get; private set; }

    /// <summary>What the milestone pays for.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Milestone amount in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Current state.</summary>
    public EscrowMilestoneStatus Status { get; private set; }

    /// <summary>Moment the milestone was unlocked, UTC.</summary>
    public DateTime? UnlockedAtUtc { get; private set; }

    /// <summary>Moment the milestone was paid, UTC.</summary>
    public DateTime? PaidAtUtc { get; private set; }

    /// <summary>Unlocks the pending milestone: its part of the money can be paid.</summary>
    public void Unlock(DateTime updatedAtUtc)
    {
        if (Status != EscrowMilestoneStatus.Pending)
        {
            throw new InvalidOperationException($"Only a pending milestone can be unlocked; the milestone is {Status}.");
        }

        Status = EscrowMilestoneStatus.Unlocked;
        UnlockedAtUtc = updatedAtUtc;
    }

    /// <summary>Pays the unlocked milestone.</summary>
    public void Pay(DateTime updatedAtUtc)
    {
        if (Status != EscrowMilestoneStatus.Unlocked)
        {
            throw new InvalidOperationException($"Only an unlocked milestone can be paid; the milestone is {Status}.");
        }

        Status = EscrowMilestoneStatus.Paid;
        PaidAtUtc = updatedAtUtc;
    }
}
