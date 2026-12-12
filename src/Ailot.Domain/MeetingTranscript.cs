namespace Ailot.Domain;

/// <summary>Summary of a meeting extracted from its transcript.</summary>
public sealed class MeetingSummary
{
    /// <summary>Human summary text.</summary>
    public required string Text { get; init; }

    /// <summary>Decisions fixed at the meeting.</summary>
    public required IReadOnlyList<string> Decisions { get; init; }

    /// <summary>Next steps of the meeting.</summary>
    public required IReadOnlyList<string> Steps { get; init; }
}

/// <summary>
/// Meeting transcript with the extracted summary: the text of the meeting, the decisions and the next
/// steps. The next steps can be turned into the task draft, so a meeting becomes a task in one move.
/// </summary>
public sealed class MeetingTranscript
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Transcript</c> column.</summary>
    public const int TranscriptMaxLength = 12000;

    /// <summary>Width of the <c>Summary</c> column.</summary>
    public const int SummaryMaxLength = 4000;

    private MeetingTranscript()
    {
    }

    /// <summary>Creates the transcript of the meeting.</summary>
    public MeetingTranscript(string title, string transcript, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Meeting title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(transcript) || transcript.Length > TranscriptMaxLength)
        {
            throw new ArgumentException($"Meeting transcript must be 1..{TranscriptMaxLength} characters.", nameof(transcript));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Transcript = transcript.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the meeting.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Full text of the meeting.</summary>
    public string Transcript { get; private set; } = string.Empty;

    /// <summary>Extracted summary of the meeting.</summary>
    public string Summary { get; private set; } = string.Empty;

    /// <summary>Task draft created from the next steps, if created.</summary>
    public Guid? TaskDraftId { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Stores the extracted summary of the meeting.</summary>
    public void SetSummary(string summary)
    {
        if (string.IsNullOrWhiteSpace(summary) || summary.Length > SummaryMaxLength)
        {
            throw new ArgumentException($"Meeting summary must be 1..{SummaryMaxLength} characters.", nameof(summary));
        }

        Summary = summary.Trim();
    }

    /// <summary>Links the task draft created from the next steps.</summary>
    public void LinkTask(Guid taskDraftId)
    {
        if (taskDraftId == Guid.Empty)
        {
            throw new ArgumentException("Task draft must have an identifier.", nameof(taskDraftId));
        }

        TaskDraftId = taskDraftId;
    }
}
