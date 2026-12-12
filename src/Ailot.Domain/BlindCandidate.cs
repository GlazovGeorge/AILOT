namespace Ailot.Domain;

/// <summary>
/// Candidate of the blind matching: until the customer shortlists the candidate, the name and the logo
/// are hidden and the offer is judged only by the cases, the stack and the industry. The shortlisting
/// reveals the name — the bias of the brand does not decide the first round.
/// </summary>
public sealed class BlindCandidate
{
    /// <summary>Width of the <c>SellerName</c> column.</summary>
    public const int SellerNameMaxLength = 200;

    /// <summary>Width of the <c>Stack</c> column.</summary>
    public const int StackMaxLength = 300;

    /// <summary>Width of the <c>Industries</c> column.</summary>
    public const int IndustriesMaxLength = 300;

    private BlindCandidate()
    {
    }

    /// <summary>Adds the candidate to the blind matching.</summary>
    public BlindCandidate(
        int order,
        string sellerName,
        string stack,
        string industries,
        int confirmedCases,
        DateTime createdAtUtc)
    {
        if (order <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Candidate order starts from one.");
        }

        if (string.IsNullOrWhiteSpace(sellerName))
        {
            throw new ArgumentException("Candidate seller name cannot be empty.", nameof(sellerName));
        }

        if (sellerName.Length > SellerNameMaxLength)
        {
            throw new ArgumentException($"Seller name cannot be longer than {SellerNameMaxLength} characters.", nameof(sellerName));
        }

        if (stack.Length > StackMaxLength)
        {
            throw new ArgumentException($"Stack cannot be longer than {StackMaxLength} characters.", nameof(stack));
        }

        if (industries.Length > IndustriesMaxLength)
        {
            throw new ArgumentException($"Industries cannot be longer than {IndustriesMaxLength} characters.", nameof(industries));
        }

        if (confirmedCases < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(confirmedCases), "Confirmed cases cannot be negative.");
        }

        Id = Guid.NewGuid();
        Order = order;
        SellerName = sellerName.Trim();
        Stack = stack.Trim();
        Industries = industries.Trim();
        ConfirmedCases = confirmedCases;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Order of the anonymous card on the screen.</summary>
    public int Order { get; private set; }

    /// <summary>Name of the seller, hidden before the shortlist.</summary>
    public string SellerName { get; private set; } = string.Empty;

    /// <summary>Stack of the executor, shown before the shortlist.</summary>
    public string Stack { get; private set; } = string.Empty;

    /// <summary>Industries of the executor, shown before the shortlist.</summary>
    public string Industries { get; private set; } = string.Empty;

    /// <summary>Number of confirmed cases, shown before the shortlist.</summary>
    public int ConfirmedCases { get; private set; }

    /// <summary>Moment the customer shortlisted the candidate, UTC; null while hidden.</summary>
    public DateTime? ShortlistedAtUtc { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>True after the customer shortlisted the candidate.</summary>
    public bool IsRevealed => ShortlistedAtUtc is not null;

    /// <summary>Anonymous label of the candidate before the shortlist.</summary>
    public string AnonymousLabel => Order switch
    {
        1 => "Исполнитель A",
        2 => "Исполнитель B",
        3 => "Исполнитель C",
        4 => "Исполнитель D",
        _ => $"Исполнитель {Order}",
    };

    /// <summary>The customer shortlists the candidate: the name is revealed.</summary>
    public void Shortlist(DateTime updatedAtUtc)
    {
        if (ShortlistedAtUtc is not null)
        {
            throw new InvalidOperationException("The candidate is already shortlisted.");
        }

        ShortlistedAtUtc = updatedAtUtc;
    }

    /// <summary>Resets the choice for a new demonstration round.</summary>
    public void Reset() => ShortlistedAtUtc = null;
}
