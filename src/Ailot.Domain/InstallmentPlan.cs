namespace Ailot.Domain;

/// <summary>State of one payment of an installment plan.</summary>
public enum InstallmentPaymentStatus
{
    /// <summary>The payment is due but not paid yet.</summary>
    Pending,

    /// <summary>The payment is paid.</summary>
    Paid,
}

/// <summary>One payment of an installment plan: due date, amount and state.</summary>
public sealed class InstallmentPayment
{
    private InstallmentPayment()
    {
    }

    internal InstallmentPayment(Guid planId, int sequence, DateTime dueDate, long amountKopecks)
    {
        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Payment must belong to a plan.", nameof(planId));
        }

        if (sequence <= 0)
        {
            throw new ArgumentException("Payment sequence starts from one.", nameof(sequence));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentException("Payment amount must be positive.", nameof(amountKopecks));
        }

        Id = Guid.NewGuid();
        PlanId = planId;
        Sequence = sequence;
        DueDate = dueDate.Date;
        AmountKopecks = amountKopecks;
        Status = InstallmentPaymentStatus.Pending;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Plan the payment belongs to.</summary>
    public Guid PlanId { get; private set; }

    /// <summary>Order of the payment in the schedule, from one.</summary>
    public int Sequence { get; private set; }

    /// <summary>Date the payment is due (UTC date).</summary>
    public DateTime DueDate { get; private set; }

    /// <summary>Payment amount in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Current state.</summary>
    public InstallmentPaymentStatus Status { get; private set; }

    /// <summary>Moment the payment was made, UTC.</summary>
    public DateTime? PaidAtUtc { get; private set; }

    /// <summary>Marks the payment as paid; early payment is allowed.</summary>
    public void MarkPaid(DateTime paidAtUtc)
    {
        if (Status == InstallmentPaymentStatus.Paid)
        {
            throw new InvalidOperationException("The installment payment is already paid.");
        }

        Status = InstallmentPaymentStatus.Paid;
        PaidAtUtc = paidAtUtc;
    }
}

/// <summary>
/// Partner installment plan of a pilot: the bank partner pays the pilot money to the platform, the
/// customer repays it in equal monthly payments after the down payment. The platform only shows the
/// schedule and the fact of repayment; the partner is simulated in the prototype.
/// </summary>
public sealed class InstallmentPlan
{
    /// <summary>Width of the <c>PartnerName</c> column.</summary>
    public const int PartnerNameMaxLength = 100;

    /// <summary>Maximum number of monthly payments.</summary>
    public const int MaxMonths = 24;

    private readonly List<InstallmentPayment> _payments = [];

    private InstallmentPlan()
    {
    }

    /// <summary>Creates the plan and builds its payment schedule.</summary>
    public InstallmentPlan(
        Guid pilotId,
        long totalKopecks,
        int downPaymentPercent,
        int months,
        string partnerName,
        DateTime createdAtUtc)
    {
        if (pilotId == Guid.Empty)
        {
            throw new ArgumentException("Plan must belong to a pilot.", nameof(pilotId));
        }

        if (totalKopecks <= 0)
        {
            throw new ArgumentException("Plan amount must be positive.", nameof(totalKopecks));
        }

        if (downPaymentPercent is < 0 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(downPaymentPercent), "Down payment must be between 0 and 90 percent.");
        }

        if (months is < 1 or > MaxMonths)
        {
            throw new ArgumentOutOfRangeException(nameof(months), $"Installment term must be between 1 and {MaxMonths} months.");
        }

        if (string.IsNullOrWhiteSpace(partnerName))
        {
            throw new ArgumentException("Plan partner name cannot be empty.", nameof(partnerName));
        }

        if (partnerName.Length > PartnerNameMaxLength)
        {
            throw new ArgumentException($"Plan partner name cannot be longer than {PartnerNameMaxLength} characters.", nameof(partnerName));
        }

        Id = Guid.NewGuid();
        PilotId = pilotId;
        TotalKopecks = totalKopecks;
        DownPaymentPercent = downPaymentPercent;
        DownPaymentKopecks = totalKopecks * downPaymentPercent / 100;
        Months = months;
        PartnerName = partnerName.Trim();
        CreatedAtUtc = createdAtUtc;
        BuildSchedule();
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Pilot the plan belongs to.</summary>
    public Guid PilotId { get; private set; }

    /// <summary>Amount of the plan in kopecks.</summary>
    public long TotalKopecks { get; private set; }

    /// <summary>Down payment share, percent.</summary>
    public int DownPaymentPercent { get; private set; }

    /// <summary>Down payment amount in kopecks.</summary>
    public long DownPaymentKopecks { get; private set; }

    /// <summary>Number of monthly payments.</summary>
    public int Months { get; private set; }

    /// <summary>Bank partner that finances the pilot.</summary>
    public string PartnerName { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Payment schedule in due order.</summary>
    public IReadOnlyList<InstallmentPayment> Payments => _payments;

    /// <summary>Amount already repaid, in kopecks.</summary>
    public long PaidKopecks => _payments.Where(p => p.Status == InstallmentPaymentStatus.Paid).Sum(p => p.AmountKopecks);

    /// <summary>True when every payment of the schedule is paid.</summary>
    public bool IsCompleted => _payments.Count > 0 && _payments.All(p => p.Status == InstallmentPaymentStatus.Paid);

    /// <summary>Marks the first pending payment of the schedule as paid.</summary>
    public InstallmentPayment PayNext(DateTime paidAtUtc)
    {
        var next = _payments.FirstOrDefault(p => p.Status == InstallmentPaymentStatus.Pending)
            ?? throw new InvalidOperationException("The installment plan has no pending payments.");

        next.MarkPaid(paidAtUtc);
        return next;
    }

    private void BuildSchedule()
    {
        var financed = TotalKopecks - DownPaymentKopecks;
        var monthPart = financed / Months;
        var sequence = 1;
        var dueDate = CreatedAtUtc.Date;

        if (DownPaymentKopecks > 0)
        {
            _payments.Add(new InstallmentPayment(Id, sequence++, dueDate, DownPaymentKopecks));
            dueDate = dueDate.AddMonths(1);
        }

        for (var month = 1; month <= Months; month++)
        {
            var amount = month == Months ? financed - monthPart * (Months - 1) : monthPart;
            _payments.Add(new InstallmentPayment(Id, sequence++, dueDate, amount));
            dueDate = dueDate.AddMonths(1);
        }
    }
}
