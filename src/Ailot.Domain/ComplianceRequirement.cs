namespace Ailot.Domain;

/// <summary>State of compliance of a solution with a requirement.</summary>
public enum ComplianceStatus
{
    /// <summary>Требование не проверялось.</summary>
    Unknown,

    /// <summary>Решение соответствует требованию.</summary>
    Compliant,

    /// <summary>Соответствует частично, есть замечания.</summary>
    Partial,

    /// <summary>Не соответствует требованию.</summary>
    NotCompliant,
}

/// <summary>
/// Compliance requirement of the library: a norm of 152-ФЗ or an industry regulator with the regulator
/// name and the industry it applies to. The solutions are linked to the requirements with a status.
/// </summary>
public sealed class ComplianceRequirement
{
    /// <summary>Width of the <c>Code</c> column.</summary>
    public const int CodeMaxLength = 40;

    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 300;

    /// <summary>Width of the <c>Regulator</c> column.</summary>
    public const int RegulatorMaxLength = 120;

    /// <summary>Width of the <c>Description</c> column.</summary>
    public const int DescriptionMaxLength = 1000;

    /// <summary>Width of the <c>Industry</c> column.</summary>
    public const int IndustryMaxLength = 120;

    private ComplianceRequirement()
    {
    }

    /// <summary>Adds a requirement to the library.</summary>
    public ComplianceRequirement(
        string code,
        string title,
        string regulator,
        string description,
        string industry,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > CodeMaxLength)
        {
            throw new ArgumentException($"Requirement code must be 1..{CodeMaxLength} characters.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Requirement title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(regulator) || regulator.Length > RegulatorMaxLength)
        {
            throw new ArgumentException($"Requirement regulator must be 1..{RegulatorMaxLength} characters.", nameof(regulator));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Length > DescriptionMaxLength)
        {
            throw new ArgumentException($"Requirement description must be 1..{DescriptionMaxLength} characters.", nameof(description));
        }

        if (industry.Length > IndustryMaxLength)
        {
            throw new ArgumentException($"Industry cannot be longer than {IndustryMaxLength} characters.", nameof(industry));
        }

        Id = Guid.NewGuid();
        Code = code.Trim();
        Title = title.Trim();
        Regulator = regulator.Trim();
        Description = description.Trim();
        Industry = industry.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Short code of the requirement, unique in the library.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Title of the requirement.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Regulator of the requirement.</summary>
    public string Regulator { get; private set; } = string.Empty;

    /// <summary>What exactly is required.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Industry of the requirement; empty means all industries.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Human label of the compliance status.</summary>
    public static string StatusLabel(ComplianceStatus status) => status switch
    {
        ComplianceStatus.Compliant => "соответствует",
        ComplianceStatus.Partial => "частично",
        ComplianceStatus.NotCompliant => "не соответствует",
        _ => "не проверено",
    };
}

/// <summary>Link of a solution to a compliance requirement with the checked status.</summary>
public sealed class ProductCompliance
{
    private ProductCompliance()
    {
    }

    /// <summary>Links the solution to the requirement with the unknown status.</summary>
    public ProductCompliance(int productId, Guid requirementId, DateTime createdAtUtc)
    {
        if (productId <= 0)
        {
            throw new ArgumentException("Compliance must belong to a solution.", nameof(productId));
        }

        if (requirementId == Guid.Empty)
        {
            throw new ArgumentException("Compliance must reference a requirement.", nameof(requirementId));
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        RequirementId = requirementId;
        Status = ComplianceStatus.Unknown;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Solution of the link.</summary>
    public int ProductId { get; private set; }

    /// <summary>Requirement of the link.</summary>
    public Guid RequirementId { get; private set; }

    /// <summary>Checked status of the solution against the requirement.</summary>
    public ComplianceStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last check, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Records the result of the compliance check.</summary>
    public void SetStatus(ComplianceStatus status, DateTime updatedAtUtc)
    {
        Status = status;
        UpdatedAtUtc = updatedAtUtc;
    }
}
