namespace Ailot.Domain;

/// <summary>Visit of the landing page with the UTM parameters of the marketing channel.</summary>
public sealed class AttributionVisit
{
    /// <summary>Width of the <c>Source</c> column.</summary>
    public const int SourceMaxLength = 100;

    /// <summary>Width of the <c>Medium</c> column.</summary>
    public const int MediumMaxLength = 100;

    /// <summary>Width of the <c>Campaign</c> column.</summary>
    public const int CampaignMaxLength = 200;

    /// <summary>Width of the <c>Landing</c> column.</summary>
    public const int LandingMaxLength = 300;

    private AttributionVisit()
    {
    }

    /// <summary>Records the visit with the marketing parameters.</summary>
    public AttributionVisit(string source, string medium, string campaign, string landing, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Length > SourceMaxLength)
        {
            throw new ArgumentException($"Visit source must be 1..{SourceMaxLength} characters.", nameof(source));
        }

        if (medium.Length > MediumMaxLength)
        {
            throw new ArgumentException($"Visit medium cannot be longer than {MediumMaxLength} characters.", nameof(medium));
        }

        if (campaign.Length > CampaignMaxLength)
        {
            throw new ArgumentException($"Visit campaign cannot be longer than {CampaignMaxLength} characters.", nameof(campaign));
        }

        if (landing.Length > LandingMaxLength)
        {
            throw new ArgumentException($"Visit landing cannot be longer than {LandingMaxLength} characters.", nameof(landing));
        }

        Id = Guid.NewGuid();
        Source = source.Trim().ToLowerInvariant();
        Medium = medium.Trim().ToLowerInvariant();
        Campaign = campaign.Trim();
        Landing = landing.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Source of the visit: utm_source.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>Medium of the visit: utm_medium.</summary>
    public string Medium { get; private set; } = string.Empty;

    /// <summary>Campaign of the visit: utm_campaign.</summary>
    public string Campaign { get; private set; } = string.Empty;

    /// <summary>Landing page of the visit.</summary>
    public string Landing { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Paid deal attributed to the visit and so to the marketing channel of the visit.</summary>
public sealed class AttributionDeal
{
    private AttributionDeal()
    {
    }

    /// <summary>Attributes the deal to the visit.</summary>
    public AttributionDeal(Guid visitId, long amountKopecks, DateTime createdAtUtc)
    {
        if (visitId == Guid.Empty)
        {
            throw new ArgumentException("Deal must reference a visit.", nameof(visitId));
        }

        if (amountKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountKopecks), "Deal amount must be positive.");
        }

        Id = Guid.NewGuid();
        VisitId = visitId;
        AmountKopecks = amountKopecks;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Visit the deal is attributed to.</summary>
    public Guid VisitId { get; private set; }

    /// <summary>Amount of the deal in kopecks.</summary>
    public long AmountKopecks { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
