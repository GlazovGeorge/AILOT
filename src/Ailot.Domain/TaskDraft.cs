namespace Ailot.Domain;

/// <summary>
/// A task draft collected from the problems the visitor checked on the analysis result.
/// Stored without a password: the identifier is the link sent by mail and is the access right.
/// </summary>
public sealed class TaskDraft
{
    private TaskDraft()
    {
    }

    /// <summary>Creates a draft; the title is required, the rest are the visitor's own words.</summary>
    public TaskDraft(string title, string problems, string directions, string potential, string? email, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Формулировка задачи не может быть пустой.", nameof(title));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Problems = problems;
        Directions = directions;
        Potential = potential;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Public identifier, also the link to the draft.</summary>
    public Guid Id { get; private set; }

    /// <summary>Task wording in the visitor's own words.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Checked problems the draft was built from, one per line.</summary>
    public string Problems { get; private set; } = string.Empty;

    /// <summary>Solution directions of the checked problems, one per line.</summary>
    public string Directions { get; private set; } = string.Empty;

    /// <summary>Summary effect estimate as shown on the result screen.</summary>
    public string Potential { get; private set; } = string.Empty;

    /// <summary>Mail the link is sent to, when the visitor left one.</summary>
    public string? Email { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Width of the <c>TzText</c> column.</summary>
    public const int TzMaxLength = 8000;

    /// <summary>Generated and edited technical task of the draft; empty when not generated yet.</summary>
    public string? TzText { get; private set; }

    /// <summary>Moment the technical task was last saved, UTC.</summary>
    public DateTime? TzUpdatedAtUtc { get; private set; }

    /// <summary>Saves the technical task of the draft: the generated text is editable.</summary>
    public void SaveTz(string text, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Technical task cannot be empty.", nameof(text));
        }

        if (text.Length > TzMaxLength)
        {
            throw new ArgumentException($"Technical task cannot be longer than {TzMaxLength} characters.", nameof(text));
        }

        TzText = text.Trim();
        TzUpdatedAtUtc = updatedAtUtc;
    }
}
