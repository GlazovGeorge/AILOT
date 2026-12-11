namespace Ailot.Domain;

/// <summary>
/// A contact left in exchange for a lead magnet result (checklist or analysis). Kept separately from
/// orders and customers: it is a marketing lead, not a buyer.
/// </summary>
public sealed class Lead
{
    private Lead()
    {
    }

    /// <summary>Creates a lead; the mail is the only required field.</summary>
    public Lead(string email, string source, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Почта не может быть пустой.", nameof(email));
        }

        if (!email.Contains('@', StringComparison.Ordinal) || email.Length < 5)
        {
            throw new ArgumentException("Почта выглядит некорректной.", nameof(email));
        }

        Id = Guid.NewGuid();
        Email = email.Trim();
        Source = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Contact mail left by the visitor.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Magnet the contact was left for: checklist, analysis, demo.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
