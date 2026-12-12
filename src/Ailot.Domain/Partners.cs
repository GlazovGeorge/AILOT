namespace Ailot.Domain;

/// <summary>
/// Integrator of the platform: the implementation partner who deploys the solutions in its region. The
/// integrator has the rating, the responsibility zone and the linked solutions.
/// </summary>
public sealed class Integrator
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Region</c> column.</summary>
    public const int RegionMaxLength = 200;

    /// <summary>Width of the <c>Industries</c> column.</summary>
    public const int IndustriesMaxLength = 300;

    /// <summary>Width of the <c>Responsibility</c> column.</summary>
    public const int ResponsibilityMaxLength = 500;

    private Integrator()
    {
    }

    /// <summary>Registers the integrator in the catalog.</summary>
    public Integrator(
        string name,
        string region,
        string industries,
        string responsibility,
        decimal rating,
        bool verified,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Integrator name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(region) || region.Length > RegionMaxLength)
        {
            throw new ArgumentException($"Integrator region must be 1..{RegionMaxLength} characters.", nameof(region));
        }

        if (industries.Length > IndustriesMaxLength)
        {
            throw new ArgumentException($"Integrator industries cannot be longer than {IndustriesMaxLength} characters.", nameof(industries));
        }

        if (string.IsNullOrWhiteSpace(responsibility) || responsibility.Length > ResponsibilityMaxLength)
        {
            throw new ArgumentException($"Integrator responsibility must be 1..{ResponsibilityMaxLength} characters.", nameof(responsibility));
        }

        if (rating is < 0m or > 5m)
        {
            throw new ArgumentOutOfRangeException(nameof(rating), "Integrator rating must be between 0 and 5.");
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Region = region.Trim();
        Industries = industries.Trim();
        Responsibility = responsibility.Trim();
        Rating = rating;
        Verified = verified;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the integrator company.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Region of the integrator.</summary>
    public string Region { get; private set; } = string.Empty;

    /// <summary>Industries of the integrator.</summary>
    public string Industries { get; private set; } = string.Empty;

    /// <summary>Zone of responsibility: what the integrator answers for.</summary>
    public string Responsibility { get; private set; } = string.Empty;

    /// <summary>Rating of the integrator from 0 to 5.</summary>
    public decimal Rating { get; private set; }

    /// <summary>True when the integrator is verified by the platform.</summary>
    public bool Verified { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Link of the integrator to the solution card.</summary>
public sealed class IntegratorProduct
{
    private IntegratorProduct()
    {
    }

    /// <summary>Links the integrator to the solution.</summary>
    public IntegratorProduct(Guid integratorId, int productId, DateTime createdAtUtc)
    {
        if (integratorId == Guid.Empty)
        {
            throw new ArgumentException("Link must reference an integrator.", nameof(integratorId));
        }

        if (productId <= 0)
        {
            throw new ArgumentException("Link must reference a solution.", nameof(productId));
        }

        Id = Guid.NewGuid();
        IntegratorId = integratorId;
        ProductId = productId;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Integrator of the link.</summary>
    public Guid IntegratorId { get; private set; }

    /// <summary>Solution of the link.</summary>
    public int ProductId { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Partner consultant of the platform with the referral link and the deal percent.</summary>
public sealed class PartnerConsultant
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Company</c> column.</summary>
    public const int CompanyMaxLength = 200;

    /// <summary>Width of the <c>Region</c> column.</summary>
    public const int RegionMaxLength = 200;

    /// <summary>Width of the <c>Code</c> column.</summary>
    public const int CodeMaxLength = 40;

    private PartnerConsultant()
    {
    }

    /// <summary>Registers the partner consultant with the referral code.</summary>
    public PartnerConsultant(
        string name,
        string company,
        string region,
        string code,
        int percent,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Partner name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(company) || company.Length > CompanyMaxLength)
        {
            throw new ArgumentException($"Partner company must be 1..{CompanyMaxLength} characters.", nameof(company));
        }

        if (string.IsNullOrWhiteSpace(region) || region.Length > RegionMaxLength)
        {
            throw new ArgumentException($"Partner region must be 1..{RegionMaxLength} characters.", nameof(region));
        }

        if (string.IsNullOrWhiteSpace(code) || code.Length > CodeMaxLength || code.Any(character => !char.IsLetterOrDigit(character) && character != '-'))
        {
            throw new ArgumentException("Partner code must be letters, digits and dashes, 1..40 characters.", nameof(code));
        }

        if (percent is < 1 or > 30)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), "Partner percent must be between 1 and 30.");
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Company = company.Trim();
        Region = region.Trim();
        Code = code.Trim().ToUpperInvariant();
        Percent = percent;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the partner.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Company of the partner.</summary>
    public string Company { get; private set; } = string.Empty;

    /// <summary>Region of the partner.</summary>
    public string Region { get; private set; } = string.Empty;

    /// <summary>Referral code of the partner.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Percent of the deal the partner receives.</summary>
    public int Percent { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Commission of the partner from the deal amount.</summary>
    public long Commission(long amountKopecks) => amountKopecks * Percent / 100;
}

/// <summary>Visit of the platform by the partner referral link.</summary>
public sealed class PartnerClick
{
    private PartnerClick()
    {
    }

    /// <summary>Records the visit by the partner code.</summary>
    public PartnerClick(Guid partnerId, string code, string? source, DateTime createdAtUtc)
    {
        if (partnerId == Guid.Empty)
        {
            throw new ArgumentException("Click must reference a partner.", nameof(partnerId));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Click code cannot be empty.", nameof(code));
        }

        Id = Guid.NewGuid();
        PartnerId = partnerId;
        Code = code.Trim().ToUpperInvariant();
        Source = source?.Trim() ?? string.Empty;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Partner of the click.</summary>
    public Guid PartnerId { get; private set; }

    /// <summary>Referral code of the click.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Source of the visit, e.g. the page.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Deal brought by the partner: the commission is the partner percent of the deal amount.</summary>
public sealed class PartnerDeal
{
    /// <summary>Width of the <c>Description</c> column.</summary>
    public const int DescriptionMaxLength = 300;

    private PartnerDeal()
    {
    }

    /// <summary>Records the deal of the partner.</summary>
    public PartnerDeal(Guid partnerId, long amountKopecks, string description, DateTime createdAtUtc)
    {
        if (partnerId == Guid.Empty)
        {
            throw new ArgumentException("Deal must reference a partner.", nameof(partnerId));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountKopecks), "Deal amount must be positive.");
        }

        Id = Guid.NewGuid();
        PartnerId = partnerId;
        AmountKopecks = amountKopecks;
        Description = description.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Partner of the deal.</summary>
    public Guid PartnerId { get; private set; }

    /// <summary>Amount of the deal in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Description of the deal.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
