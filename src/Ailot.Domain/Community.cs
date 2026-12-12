namespace Ailot.Domain;

/// <summary>Guide or template of the platform library: a practical article on a business topic.</summary>
public sealed class GuideItem
{
    /// <summary>Width of the <c>Code</c> column.</summary>
    public const int CodeMaxLength = 40;

    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Category</c> column.</summary>
    public const int CategoryMaxLength = 80;

    /// <summary>Width of the <c>Summary</c> column.</summary>
    public const int SummaryMaxLength = 500;

    /// <summary>Width of the <c>Body</c> column.</summary>
    public const int BodyMaxLength = 6000;

    /// <summary>Width of the <c>Tags</c> column.</summary>
    public const int TagsMaxLength = 300;

    private GuideItem()
    {
    }

    /// <summary>Adds the guide to the library.</summary>
    public GuideItem(
        string code,
        string title,
        string category,
        string summary,
        string body,
        string tags,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > CodeMaxLength)
        {
            throw new ArgumentException($"Guide code must be 1..{CodeMaxLength} characters.", nameof(code));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Guide title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(category) || category.Length > CategoryMaxLength)
        {
            throw new ArgumentException($"Guide category must be 1..{CategoryMaxLength} characters.", nameof(category));
        }

        if (string.IsNullOrWhiteSpace(summary) || summary.Length > SummaryMaxLength)
        {
            throw new ArgumentException($"Guide summary must be 1..{SummaryMaxLength} characters.", nameof(summary));
        }

        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"Guide body must be 1..{BodyMaxLength} characters.", nameof(body));
        }

        if (tags.Length > TagsMaxLength)
        {
            throw new ArgumentException($"Guide tags cannot be longer than {TagsMaxLength} characters.", nameof(tags));
        }

        Id = Guid.NewGuid();
        Code = code.Trim();
        Title = title.Trim();
        Category = category.Trim();
        Summary = summary.Trim();
        Body = body.Trim();
        Tags = tags.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Short code of the guide.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Title of the guide.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Category of the library: briefing, KPI, documents, money, data, marketing.</summary>
    public string Category { get; private set; } = string.Empty;

    /// <summary>Short summary shown in the list.</summary>
    public string Summary { get; private set; } = string.Empty;

    /// <summary>Full text of the guide.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Comma-separated tags of the guide.</summary>
    public string Tags { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Webinar or demo day of the platform.</summary>
public sealed class Webinar
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Speaker</c> column.</summary>
    public const int SpeakerMaxLength = 200;

    /// <summary>Width of the <c>Format</c> column.</summary>
    public const int FormatMaxLength = 80;

    /// <summary>Width of the <c>JoinUrl</c> column.</summary>
    public const int JoinUrlMaxLength = 500;

    /// <summary>Width of the <c>Description</c> column.</summary>
    public const int DescriptionMaxLength = 1000;

    /// <summary>Width of the <c>Questions</c> column of the registration.</summary>
    public const int QuestionMaxLength = 1000;

    /// <summary>Maximum capacity of the webinar by default.</summary>
    public const int DefaultCapacity = 100;

    private Webinar()
    {
    }

    /// <summary>Adds the webinar to the schedule.</summary>
    public Webinar(
        string title,
        string speaker,
        DateTime startsAtUtc,
        string format,
        int capacity,
        string joinUrl,
        string description,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Webinar title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(speaker) || speaker.Length > SpeakerMaxLength)
        {
            throw new ArgumentException($"Webinar speaker must be 1..{SpeakerMaxLength} characters.", nameof(speaker));
        }

        if (capacity is < 1 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Webinar capacity must be 1..10000.");
        }

        if (string.IsNullOrWhiteSpace(format) || format.Length > FormatMaxLength)
        {
            throw new ArgumentException($"Webinar format must be 1..{FormatMaxLength} characters.", nameof(format));
        }

        if (joinUrl.Length > JoinUrlMaxLength)
        {
            throw new ArgumentException($"Webinar join url cannot be longer than {JoinUrlMaxLength} characters.", nameof(joinUrl));
        }

        if (description.Length > DescriptionMaxLength)
        {
            throw new ArgumentException($"Webinar description cannot be longer than {DescriptionMaxLength} characters.", nameof(description));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Speaker = speaker.Trim();
        StartsAtUtc = startsAtUtc;
        Format = format.Trim();
        Capacity = capacity;
        JoinUrl = joinUrl.Trim();
        Description = description.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the webinar.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Speaker of the webinar.</summary>
    public string Speaker { get; private set; } = string.Empty;

    /// <summary>Start of the webinar, UTC.</summary>
    public DateTime StartsAtUtc { get; private set; }

    /// <summary>Format: online or demo day.</summary>
    public string Format { get; private set; } = string.Empty;

    /// <summary>Capacity of the webinar.</summary>
    public int Capacity { get; private set; }

    /// <summary>Link to the room, demo value.</summary>
    public string JoinUrl { get; private set; } = string.Empty;

    /// <summary>What the webinar is about.</summary>
    public string Description { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Registration of a participant for the webinar with the question to the speaker.</summary>
public sealed class WebinarRegistration
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Email</c> column.</summary>
    public const int EmailMaxLength = 320;

    private WebinarRegistration()
    {
    }

    /// <summary>Registers the participant.</summary>
    public WebinarRegistration(Guid webinarId, string name, string email, string question, DateTime createdAtUtc)
    {
        if (webinarId == Guid.Empty)
        {
            throw new ArgumentException("Registration must reference a webinar.", nameof(webinarId));
        }

        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Participant name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(email) || email.Length > EmailMaxLength || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Participant email must be a valid address.", nameof(email));
        }

        if (question.Length > Webinar.QuestionMaxLength)
        {
            throw new ArgumentException($"Question cannot be longer than {Webinar.QuestionMaxLength} characters.", nameof(question));
        }

        Id = Guid.NewGuid();
        WebinarId = webinarId;
        Name = name.Trim();
        Email = email.Trim();
        Question = question.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Webinar of the registration.</summary>
    public Guid WebinarId { get; private set; }

    /// <summary>Name of the participant.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Email of the participant.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>Question to the speaker, if asked.</summary>
    public string Question { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
