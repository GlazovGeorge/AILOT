namespace Ailot.Domain;

/// <summary>Paid plan of the executor.</summary>
public enum ProPlan
{
    /// <summary>Бесплатный тариф.</summary>
    Free,

    /// <summary>Платный тариф Pro.</summary>
    Pro,
}

/// <summary>
/// Pro subscription of the executor: the paid plan with the limits of solutions and responses and the
/// priority placement in the matching. The payment is simulated in the prototype; the plan, its price
/// and the limits are platform settings.
/// </summary>
public sealed class ProSubscription
{
    /// <summary>Width of the <c>SellerName</c> column.</summary>
    public const int SellerNameMaxLength = 200;

    private ProSubscription()
    {
    }

    /// <summary>Creates the free subscription of the executor.</summary>
    public ProSubscription(
        string sellerName,
        int freeSolutionsLimit,
        int freeResponsesLimit,
        DateTime sinceUtc)
    {
        if (string.IsNullOrWhiteSpace(sellerName) || sellerName.Length > SellerNameMaxLength)
        {
            throw new ArgumentException($"Seller name must be 1..{SellerNameMaxLength} characters.", nameof(sellerName));
        }

        if (freeSolutionsLimit < 0 || freeResponsesLimit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(freeSolutionsLimit), "Limits cannot be negative.");
        }

        Id = Guid.NewGuid();
        SellerName = sellerName.Trim();
        Plan = ProPlan.Free;
        MaxSolutions = freeSolutionsLimit;
        MaxResponses = freeResponsesLimit;
        ResponsesUsed = 0;
        SinceUtc = sinceUtc;
        UpdatedAtUtc = sinceUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the executor.</summary>
    public string SellerName { get; private set; } = string.Empty;

    /// <summary>Current plan.</summary>
    public ProPlan Plan { get; private set; }

    /// <summary>Monthly price of the plan in kopecks; zero for the free plan.</summary>
    public long MonthlyPriceKopecks { get; private set; }

    /// <summary>Limit of the solution cards of the plan.</summary>
    public int MaxSolutions { get; private set; }

    /// <summary>Limit of the responses per month.</summary>
    public int MaxResponses { get; private set; }

    /// <summary>Responses used in the current month.</summary>
    public int ResponsesUsed { get; private set; }

    /// <summary>Start of the current period, UTC.</summary>
    public DateTime SinceUtc { get; private set; }

    /// <summary>End of the paid period, UTC; null for the free plan.</summary>
    public DateTime? UntilUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>True while the paid plan is active.</summary>
    public bool IsPro => Plan == ProPlan.Pro;

    /// <summary>Upgrades the executor to the Pro plan for the paid period.</summary>
    public void Upgrade(long monthlyPriceKopecks, int maxSolutions, int maxResponses, DateTime untilUtc, DateTime updatedAtUtc)
    {
        if (monthlyPriceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyPriceKopecks), "Pro price must be positive.");
        }

        if (maxSolutions <= 0 || maxResponses <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSolutions), "Pro limits must be positive.");
        }

        if (untilUtc <= updatedAtUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(untilUtc), "The paid period must end in the future.");
        }

        Plan = ProPlan.Pro;
        MonthlyPriceKopecks = monthlyPriceKopecks;
        MaxSolutions = maxSolutions;
        MaxResponses = maxResponses;
        SinceUtc = updatedAtUtc;
        UntilUtc = untilUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Cancels the paid plan and returns the free limits.</summary>
    public void Cancel(int freeSolutionsLimit, int freeResponsesLimit, DateTime updatedAtUtc)
    {
        Plan = ProPlan.Free;
        MonthlyPriceKopecks = 0;
        MaxSolutions = freeSolutionsLimit;
        MaxResponses = freeResponsesLimit;
        UntilUtc = null;
        SinceUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Registers one response of the executor within the monthly limit.</summary>
    public void RegisterResponse(DateTime updatedAtUtc)
    {
        if (ResponsesUsed >= MaxResponses)
        {
            throw new InvalidOperationException("The monthly response limit of the plan is reached.");
        }

        ResponsesUsed++;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Resets the monthly counter of the responses.</summary>
    public void StartNewPeriod(DateTime periodStartUtc)
    {
        ResponsesUsed = 0;
        SinceUtc = periodStartUtc;
        UpdatedAtUtc = periodStartUtc;
    }
}
