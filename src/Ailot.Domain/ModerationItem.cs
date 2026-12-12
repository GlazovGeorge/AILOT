namespace Ailot.Domain;

/// <summary>Kind of an item in the moderation queue.</summary>
public enum ModerationItemKind
{
    /// <summary>Карточка решения.</summary>
    ProductCard,

    /// <summary>Отзыв.</summary>
    Review,

    /// <summary>Вопрос или ответ.</summary>
    Question,
}

/// <summary>State of a moderation item.</summary>
public enum ModerationItemStatus
{
    /// <summary>Ждёт решения модератора.</summary>
    Pending,

    /// <summary>Одобрено.</summary>
    Approved,

    /// <summary>Отклонено.</summary>
    Rejected,
}

/// <summary>
/// Item of the moderation queue: a solution card, a review or a question that waits for the decision of
/// the moderator. The model hint is a suggestion of the platform text check (markers of risky claims and
/// contacts); the decision always belongs to the moderator.
/// </summary>
public sealed class ModerationItem
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Content</c> column.</summary>
    public const int ContentMaxLength = 2000;

    /// <summary>Width of the <c>ModelHint</c> column.</summary>
    public const int ModelHintMaxLength = 500;

    private ModerationItem()
    {
    }

    /// <summary>Adds an item to the moderation queue.</summary>
    public ModerationItem(
        ModerationItemKind kind,
        string title,
        string content,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Moderation title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Moderation title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Moderation content cannot be empty.", nameof(content));
        }

        if (content.Length > ContentMaxLength)
        {
            throw new ArgumentException($"Moderation content cannot be longer than {ContentMaxLength} characters.", nameof(content));
        }

        Id = Guid.NewGuid();
        Kind = kind;
        Title = title.Trim();
        Content = content.Trim();
        Status = ModerationItemStatus.Pending;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Kind of the item.</summary>
    public ModerationItemKind Kind { get; private set; }

    /// <summary>Short title of the item.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Content of the item.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public ModerationItemStatus Status { get; private set; }

    /// <summary>Suggestion of the platform text check, if the check has run.</summary>
    public string? ModelHint { get; private set; }

    /// <summary>Proposed verdict of the check, if the check has run.</summary>
    public string? ProposedVerdict { get; private set; }

    /// <summary>Risk score of the check from 0 to 100.</summary>
    public int? CheckScore { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the decision, UTC.</summary>
    public DateTime? ReviewedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Records the hint of the text check.</summary>
    public void SetModelHint(string hint, string verdict, int score, DateTime updatedAtUtc)
    {
        if (Status != ModerationItemStatus.Pending)
        {
            throw new InvalidOperationException("The hint can be computed only for a pending item.");
        }

        ModelHint = Require(hint, ModelHintMaxLength, nameof(hint));
        ProposedVerdict = Require(verdict, 40, nameof(verdict));
        CheckScore = score is < 0 or > 100 ? throw new ArgumentOutOfRangeException(nameof(score), "Check score must be between 0 and 100.") : score;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>The moderator approves the item.</summary>
    public void Approve(DateTime reviewedAtUtc)
    {
        TransitionTo(ModerationItemStatus.Approved);
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>The moderator rejects the item.</summary>
    public void Reject(DateTime reviewedAtUtc)
    {
        TransitionTo(ModerationItemStatus.Rejected);
        ReviewedAtUtc = reviewedAtUtc;
        UpdatedAtUtc = reviewedAtUtc;
    }

    /// <summary>Human label of the item kind.</summary>
    public static string KindLabel(ModerationItemKind kind) => kind switch
    {
        ModerationItemKind.ProductCard => "карточка решения",
        ModerationItemKind.Review => "отзыв",
        ModerationItemKind.Question => "вопрос",
        _ => string.Empty,
    };

    /// <summary>Human label of the item state.</summary>
    public static string StatusLabel(ModerationItemStatus status) => status switch
    {
        ModerationItemStatus.Approved => "одобрено",
        ModerationItemStatus.Rejected => "отклонено",
        _ => "ждёт решения",
    };

    private void TransitionTo(ModerationItemStatus status)
    {
        if (Status != ModerationItemStatus.Pending)
        {
            throw new InvalidOperationException($"Only a pending item can be closed; the item is {Status}.");
        }

        Status = status;
    }

    private static string Require(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value cannot be empty.", parameterName);
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"Value cannot be longer than {maxLength} characters.", parameterName);
        }

        return value.Trim();
    }
}
