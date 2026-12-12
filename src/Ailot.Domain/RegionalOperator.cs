namespace Ailot.Domain;

/// <summary>
/// Regional operator of the platform: a partner with its own region and a limited role. The operator
/// sees only the deals of its funnel and does not see the deals of other operators.
/// </summary>
public sealed class RegionalOperator
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Region</c> column.</summary>
    public const int RegionMaxLength = 120;

    /// <summary>Width of the <c>Permissions</c> column.</summary>
    public const int PermissionsMaxLength = 500;

    private RegionalOperator()
    {
    }

    /// <summary>Registers the regional operator.</summary>
    public RegionalOperator(string name, string region, string permissions, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Operator name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(region) || region.Length > RegionMaxLength)
        {
            throw new ArgumentException($"Operator region must be 1..{RegionMaxLength} characters.", nameof(region));
        }

        if (string.IsNullOrWhiteSpace(permissions) || permissions.Length > PermissionsMaxLength)
        {
            throw new ArgumentException($"Operator permissions must be 1..{PermissionsMaxLength} characters.", nameof(permissions));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Region = region.Trim();
        Permissions = permissions.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the operator.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Region of the operator: only the deals of this region are visible.</summary>
    public string Region { get; private set; } = string.Empty;

    /// <summary>Rights of the operator role, one per line.</summary>
    public string Permissions { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Deal of the operator funnel: a lead, a pilot or an escrow of the operator region.</summary>
public sealed class OperatorDeal
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Stage</c> column.</summary>
    public const int StageMaxLength = 80;

    /// <summary>Width of the <c>CustomerName</c> column.</summary>
    public const int CustomerNameMaxLength = 300;

    private OperatorDeal()
    {
    }

    /// <summary>Adds a deal to the funnel of the operator.</summary>
    public OperatorDeal(
        Guid operatorId,
        string title,
        string customerName,
        long amountKopecks,
        string stage,
        DateTime createdAtUtc)
    {
        if (operatorId == Guid.Empty)
        {
            throw new ArgumentException("Deal must belong to an operator.", nameof(operatorId));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Deal title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > CustomerNameMaxLength)
        {
            throw new ArgumentException($"Customer name must be 1..{CustomerNameMaxLength} characters.", nameof(customerName));
        }

        if (amountKopecks < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountKopecks), "Deal amount cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(stage) || stage.Length > StageMaxLength)
        {
            throw new ArgumentException($"Deal stage must be 1..{StageMaxLength} characters.", nameof(stage));
        }

        Id = Guid.NewGuid();
        OperatorId = operatorId;
        Title = title.Trim();
        CustomerName = customerName.Trim();
        AmountKopecks = amountKopecks;
        Stage = stage.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Operator who owns the deal.</summary>
    public Guid OperatorId { get; private set; }

    /// <summary>Title of the deal.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Customer of the deal.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Amount of the deal in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Stage of the deal in the funnel.</summary>
    public string Stage { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
