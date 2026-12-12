namespace Ailot.Domain;

/// <summary>
/// A confirmed case of an executor: what was done and the confirmed result. Reputation is built from
/// confirmed cases, not from reviews. The identifier is a random GUID generated in the constructor.
/// </summary>
public sealed class ConfirmedCase
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Result</c> column.</summary>
    public const int ResultMaxLength = 300;

    /// <summary>Width of the <c>Term</c> column.</summary>
    public const int TermMaxLength = 60;

    private ConfirmedCase()
    {
    }

    /// <summary>Creates a confirmed case.</summary>
    public ConfirmedCase(string title, string result, string term, string executorUserId, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Case title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Case title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(result))
        {
            throw new ArgumentException("Case result cannot be empty.", nameof(result));
        }

        if (result.Length > ResultMaxLength)
        {
            throw new ArgumentException($"Case result cannot be longer than {ResultMaxLength} characters.", nameof(result));
        }

        Id = Guid.NewGuid();
        Title = title;
        Result = result;
        Term = term.Length > TermMaxLength ? term[..TermMaxLength] : term;
        ExecutorUserId = executorUserId;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Random public identifier of the case.</summary>
    public Guid Id { get; private set; }

    /// <summary>What was done.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Confirmed result, in the language of business.</summary>
    public string Result { get; private set; } = string.Empty;

    /// <summary>Term of the case.</summary>
    public string Term { get; private set; } = string.Empty;

    /// <summary>Account of the executor who ran the case.</summary>
    public string ExecutorUserId { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
