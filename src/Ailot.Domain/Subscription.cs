namespace Ailot.Domain;

/// <summary>
/// A subscription of an executor to new tasks: mail plus an optional industry filter. Alerts are sent
/// to this address when a matching task appears.
/// </summary>
public sealed class Subscription
{
    private Subscription()
    {
    }

    /// <summary>Creates a subscription; the mail is required, the industry is an optional filter.</summary>
    public Subscription(string email, string? industry, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Почта выглядит некорректной.", nameof(email));
        }

        Id = Guid.NewGuid();
        Email = email.Trim();
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Mail the alerts are sent to.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Industry filter of the subscription, when set.</summary>
    public string? Industry { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
