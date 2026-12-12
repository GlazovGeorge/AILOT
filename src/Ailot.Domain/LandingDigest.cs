namespace Ailot.Domain;

/// <summary>Kind of the A/B experiment.</summary>
public enum AbExperimentKind
{
    /// <summary>Варианты лендинга.</summary>
    Landing,

    /// <summary>Варианты сообщения или письма.</summary>
    Message,
}

/// <summary>Kind of the A/B event.</summary>
public enum AbEventKind
{
    /// <summary>Показ варианта.</summary>
    View,

    /// <summary>Целевое действие варианта.</summary>
    Conversion,
}

/// <summary>
/// A/B experiment of the platform: two variants of the landing page or the message with the split of the
/// visitors and the conversion statistics of every variant.
/// </summary>
public sealed class AbExperiment
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>VariantA</c> column.</summary>
    public const int VariantMaxLength = 500;

    private AbExperiment()
    {
    }

    /// <summary>Creates the experiment with the two variants.</summary>
    public AbExperiment(string name, string variantA, string variantB, AbExperimentKind kind, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Experiment name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(variantA) || variantA.Length > VariantMaxLength)
        {
            throw new ArgumentException($"Variant A must be 1..{VariantMaxLength} characters.", nameof(variantA));
        }

        if (string.IsNullOrWhiteSpace(variantB) || variantB.Length > VariantMaxLength)
        {
            throw new ArgumentException($"Variant B must be 1..{VariantMaxLength} characters.", nameof(variantB));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        VariantA = variantA.Trim();
        VariantB = variantB.Trim();
        Kind = kind;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the experiment.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Text of the variant A.</summary>
    public string VariantA { get; private set; } = string.Empty;

    /// <summary>Text of the variant B.</summary>
    public string VariantB { get; private set; } = string.Empty;

    /// <summary>Kind of the experiment.</summary>
    public AbExperimentKind Kind { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Event of the A/B experiment: a view or a conversion of one variant.</summary>
public sealed class AbEvent
{
    /// <summary>Variant A code.</summary>
    public const string VariantA = "A";

    /// <summary>Variant B code.</summary>
    public const string VariantB = "B";

    private AbEvent()
    {
    }

    /// <summary>Records the event of the variant.</summary>
    public AbEvent(Guid experimentId, string variant, AbEventKind kind, DateTime createdAtUtc)
    {
        if (experimentId == Guid.Empty)
        {
            throw new ArgumentException("Event must reference an experiment.", nameof(experimentId));
        }

        if (variant is not VariantA and not VariantB)
        {
            throw new ArgumentException("Variant must be A or B.", nameof(variant));
        }

        Id = Guid.NewGuid();
        ExperimentId = experimentId;
        Variant = variant;
        Kind = kind;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Experiment of the event.</summary>
    public Guid ExperimentId { get; private set; }

    /// <summary>Variant of the event.</summary>
    public string Variant { get; private set; } = string.Empty;

    /// <summary>Kind of the event.</summary>
    public AbEventKind Kind { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Subscriber of the industry digest of the platform.</summary>
public sealed class DigestSubscriber
{
    /// <summary>Width of the <c>Email</c> column.</summary>
    public const int EmailMaxLength = 320;

    /// <summary>Width of the <c>Industry</c> column.</summary>
    public const int IndustryMaxLength = 120;

    private DigestSubscriber()
    {
    }

    /// <summary>Subscribes the reader to the digest.</summary>
    public DigestSubscriber(string email, string industry, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > EmailMaxLength || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Subscriber email must be a valid address.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(industry) || industry.Length > IndustryMaxLength)
        {
            throw new ArgumentException($"Digest industry must be 1..{IndustryMaxLength} characters.", nameof(industry));
        }

        Id = Guid.NewGuid();
        Email = email.Trim();
        Industry = industry.Trim();
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Email of the subscriber.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Industry of the digest.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>True while the subscription is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the unsubscribe, UTC.</summary>
    public DateTime? UnsubscribedAtUtc { get; private set; }

    /// <summary>Unsubscribes the reader.</summary>
    public void Unsubscribe(DateTime updatedAtUtc)
    {
        if (!IsActive)
        {
            throw new InvalidOperationException("The subscription is already cancelled.");
        }

        IsActive = false;
        UnsubscribedAtUtc = updatedAtUtc;
    }

    /// <summary>Restores the subscription.</summary>
    public void Resubscribe(DateTime updatedAtUtc)
    {
        IsActive = true;
        UnsubscribedAtUtc = null;
        CreatedAtUtc = updatedAtUtc;
    }
}

/// <summary>Issue of the industry digest with the new solutions and cases of the period.</summary>
public sealed class DigestIssue
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Industry</c> column.</summary>
    public const int IndustryMaxLength = 120;

    /// <summary>Width of the <c>Content</c> column.</summary>
    public const int ContentMaxLength = 6000;

    private DigestIssue()
    {
    }

    /// <summary>Creates the digest issue.</summary>
    public DigestIssue(string title, string industry, string content, int recipients, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Digest title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(industry) || industry.Length > IndustryMaxLength)
        {
            throw new ArgumentException($"Digest industry must be 1..{IndustryMaxLength} characters.", nameof(industry));
        }

        if (string.IsNullOrWhiteSpace(content) || content.Length > ContentMaxLength)
        {
            throw new ArgumentException($"Digest content must be 1..{ContentMaxLength} characters.", nameof(content));
        }

        if (recipients < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(recipients), "Recipients count cannot be negative.");
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Industry = industry.Trim();
        Content = content.Trim();
        Recipients = recipients;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the issue.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Industry of the issue.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>Content of the issue.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>Number of the recipients of the issue.</summary>
    public int Recipients { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
