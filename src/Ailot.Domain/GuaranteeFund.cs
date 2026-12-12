namespace Ailot.Domain;

/// <summary>Kind of a warranty fund operation.</summary>
public enum GuaranteeFundOperationKind
{
    /// <summary>Пополнение резерва (оператор или партнёр-страховщик).</summary>
    TopUp,

    /// <summary>Отчисление с оплаты пилота.</summary>
    Contribution,

    /// <summary>Возврат при провале пилота.</summary>
    Payout,
}

/// <summary>One operation of the guarantee fund: a top-up, a contribution or a payout.</summary>
public sealed class GuaranteeFundOperation
{
    /// <summary>Width of the <c>Reason</c> column.</summary>
    public const int ReasonMaxLength = 300;

    private GuaranteeFundOperation()
    {
    }

    internal GuaranteeFundOperation(
        Guid fundId,
        GuaranteeFundOperationKind kind,
        long amountKopecks,
        string reason,
        Guid? pilotId,
        DateTime createdAtUtc)
    {
        if (fundId == Guid.Empty)
        {
            throw new ArgumentException("Operation must belong to the fund.", nameof(fundId));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountKopecks), "Operation amount must be positive.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Operation reason cannot be empty.", nameof(reason));
        }

        Id = Guid.NewGuid();
        FundId = fundId;
        Kind = kind;
        AmountKopecks = amountKopecks;
        Reason = reason.Trim();
        PilotId = pilotId;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Fund the operation belongs to.</summary>
    public Guid FundId { get; private set; }

    /// <summary>Kind of the operation.</summary>
    public GuaranteeFundOperationKind Kind { get; private set; }

    /// <summary>Amount in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Why the operation happened.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Pilot the operation belongs to, if any.</summary>
    public Guid? PilotId { get; private set; }

    /// <summary>Moment of the operation, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>True when the operation adds money to the fund.</summary>
    public bool IsIncome => Kind != GuaranteeFundOperationKind.Payout;
}

/// <summary>
/// Guarantee fund of the platform: the reserve that covers the refund when a pilot fails and the
/// escrow cannot return the money (it is already paid out or in dispute). The fund rules — the initial
/// balance, the contribution from each payment and the payout limit — are platform settings.
/// </summary>
public sealed class GuaranteeFund
{
    private readonly List<GuaranteeFundOperation> _operations = [];

    private GuaranteeFund()
    {
    }

    /// <summary>Creates the fund with a starting balance and a top-up operation.</summary>
    public GuaranteeFund(long initialBalanceKopecks, DateTime createdAtUtc)
    {
        if (initialBalanceKopecks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(initialBalanceKopecks), "Initial balance cannot be negative.");
        }

        Id = Guid.NewGuid();
        BalanceKopecks = initialBalanceKopecks;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
        if (initialBalanceKopecks > 0)
        {
            _operations.Add(new GuaranteeFundOperation(
                Id,
                GuaranteeFundOperationKind.TopUp,
                initialBalanceKopecks,
                "Стартовый резерв гарантийного фонда",
                null,
                createdAtUtc));
        }
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Current balance of the fund in kopecks.</summary>
    public long BalanceKopecks { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Operations of the fund, newest first.</summary>
    public IReadOnlyList<GuaranteeFundOperation> Operations => _operations.OrderByDescending(operation => operation.CreatedAtUtc).ToList();

    /// <summary>Adds money to the reserve.</summary>
    public GuaranteeFundOperation TopUp(long amountKopecks, string reason, DateTime updatedAtUtc)
    {
        var operation = new GuaranteeFundOperation(Id, GuaranteeFundOperationKind.TopUp, amountKopecks, reason, null, updatedAtUtc);
        _operations.Add(operation);
        BalanceKopecks += amountKopecks;
        UpdatedAtUtc = updatedAtUtc;
        return operation;
    }

    /// <summary>Adds the contribution of a paid pilot to the reserve.</summary>
    public GuaranteeFundOperation Contribute(long amountKopecks, string reason, Guid? pilotId, DateTime updatedAtUtc)
    {
        var operation = new GuaranteeFundOperation(Id, GuaranteeFundOperationKind.Contribution, amountKopecks, reason, pilotId, updatedAtUtc);
        _operations.Add(operation);
        BalanceKopecks += amountKopecks;
        UpdatedAtUtc = updatedAtUtc;
        return operation;
    }

    /// <summary>True when the fund can cover the payout under its limit.</summary>
    public bool CanCover(long amountKopecks, long maxPayoutKopecks) =>
        amountKopecks > 0 && amountKopecks <= maxPayoutKopecks && BalanceKopecks >= amountKopecks;

    /// <summary>Pays the refund of a failed pilot from the reserve within the limit.</summary>
    public GuaranteeFundOperation PayOut(long amountKopecks, long maxPayoutKopecks, string reason, Guid? pilotId, DateTime updatedAtUtc)
    {
        if (!CanCover(amountKopecks, maxPayoutKopecks))
        {
            throw new InvalidOperationException("The fund cannot cover the payout: the amount exceeds the limit or the balance.");
        }

        var operation = new GuaranteeFundOperation(Id, GuaranteeFundOperationKind.Payout, amountKopecks, reason, pilotId, updatedAtUtc);
        _operations.Add(operation);
        BalanceKopecks -= amountKopecks;
        UpdatedAtUtc = updatedAtUtc;
        return operation;
    }
}
