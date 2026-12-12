namespace Ailot.Domain;

/// <summary>State of the mentorship consultation booking.</summary>
public enum MentorBookingStatus
{
    /// <summary>Консультация забронирована, оплата не прошла.</summary>
    Booked,

    /// <summary>Консультация оплачена (демо-платёж).</summary>
    Paid,

    /// <summary>Консультация отменена.</summary>
    Cancelled,
}

/// <summary>Mentor of the platform: an experienced specialist who consults the young teams by the hour.</summary>
public sealed class Mentor
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Bio</c> column.</summary>
    public const int BioMaxLength = 1000;

    /// <summary>Width of the <c>Industries</c> column.</summary>
    public const int IndustriesMaxLength = 300;

    private Mentor()
    {
    }

    /// <summary>Registers the mentor in the marketplace.</summary>
    public Mentor(
        string name,
        string title,
        string bio,
        string industries,
        long ratePerHourKopecks,
        bool verified,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Mentor name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Mentor title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(bio) || bio.Length > BioMaxLength)
        {
            throw new ArgumentException($"Mentor bio must be 1..{BioMaxLength} characters.", nameof(bio));
        }

        if (industries.Length > IndustriesMaxLength)
        {
            throw new ArgumentException($"Mentor industries cannot be longer than {IndustriesMaxLength} characters.", nameof(industries));
        }

        if (ratePerHourKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ratePerHourKopecks), "Mentor rate must be positive.");
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        Title = title.Trim();
        Bio = bio.Trim();
        Industries = industries.Trim();
        RatePerHourKopecks = ratePerHourKopecks;
        Verified = verified;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the mentor.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Position of the mentor.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>What the mentor helps with.</summary>
    public string Bio { get; private set; } = string.Empty;

    /// <summary>Industries of the mentor.</summary>
    public string Industries { get; private set; } = string.Empty;

    /// <summary>Price of an hour of consultation in kopecks.</summary>
    public long RatePerHourKopecks { get; private set; }

    /// <summary>True when the mentor is verified by the platform.</summary>
    public bool Verified { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>
/// Booking of the mentor consultation: the junior team books the mentor for a slot and pays the demo
/// price; the payment is simulated in the prototype.
/// </summary>
public sealed class MentorBooking
{
    /// <summary>Width of the <c>JuniorName</c> column.</summary>
    public const int JuniorNameMaxLength = 200;

    private MentorBooking()
    {
    }

    /// <summary>Books the consultation of the mentor.</summary>
    public MentorBooking(
        Guid mentorId,
        string juniorName,
        DateTime startsAtUtc,
        long priceKopecks,
        DateTime createdAtUtc)
    {
        if (mentorId == Guid.Empty)
        {
            throw new ArgumentException("Booking must reference a mentor.", nameof(mentorId));
        }

        if (string.IsNullOrWhiteSpace(juniorName) || juniorName.Length > JuniorNameMaxLength)
        {
            throw new ArgumentException($"Junior name must be 1..{JuniorNameMaxLength} characters.", nameof(juniorName));
        }

        if (priceKopecks <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(priceKopecks), "Consultation price must be positive.");
        }

        Id = Guid.NewGuid();
        MentorId = mentorId;
        JuniorName = juniorName.Trim();
        StartsAtUtc = startsAtUtc;
        PriceKopecks = priceKopecks;
        Status = MentorBookingStatus.Booked;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Mentor of the booking.</summary>
    public Guid MentorId { get; private set; }

    /// <summary>Name of the junior team.</summary>
    public string JuniorName { get; private set; } = string.Empty;

    /// <summary>Start of the consultation, UTC.</summary>
    public DateTime StartsAtUtc { get; private set; }

    /// <summary>Price of the consultation in kopecks.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Current state of the booking.</summary>
    public MentorBookingStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Pays the consultation, simulated by the platform.</summary>
    public void Pay(DateTime updatedAtUtc)
    {
        if (Status == MentorBookingStatus.Cancelled)
        {
            throw new InvalidOperationException("The cancelled consultation cannot be paid.");
        }

        if (Status == MentorBookingStatus.Paid)
        {
            throw new InvalidOperationException("The consultation is already paid.");
        }

        Status = MentorBookingStatus.Paid;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Cancels the booking.</summary>
    public void Cancel(DateTime updatedAtUtc)
    {
        if (Status == MentorBookingStatus.Cancelled)
        {
            throw new InvalidOperationException("The consultation is already cancelled.");
        }

        Status = MentorBookingStatus.Cancelled;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the booking status.</summary>
    public static string StatusLabel(MentorBookingStatus status) => status switch
    {
        MentorBookingStatus.Paid => "оплачена",
        MentorBookingStatus.Cancelled => "отменена",
        _ => "забронирована",
    };
}

/// <summary>State of the forum question.</summary>
public enum ForumQuestionStatus
{
    /// <summary>Вопрос ждёт модерации.</summary>
    Pending,

    /// <summary>Вопрос одобрен и виден в ленте.</summary>
    Approved,

    /// <summary>Вопрос отклонён модератором.</summary>
    Rejected,
}

/// <summary>Question of the industry forum with the moderation state.</summary>
public sealed class ForumQuestion
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Body</c> column.</summary>
    public const int BodyMaxLength = 4000;

    /// <summary>Width of the <c>Industry</c> column.</summary>
    public const int IndustryMaxLength = 120;

    /// <summary>Width of the <c>Author</c> column.</summary>
    public const int AuthorMaxLength = 200;

    private ForumQuestion()
    {
    }

    /// <summary>Asks a question on the industry forum.</summary>
    public ForumQuestion(string title, string body, string industry, string author, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Question title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"Question body must be 1..{BodyMaxLength} characters.", nameof(body));
        }

        if (string.IsNullOrWhiteSpace(industry) || industry.Length > IndustryMaxLength)
        {
            throw new ArgumentException($"Question industry must be 1..{IndustryMaxLength} characters.", nameof(industry));
        }

        if (string.IsNullOrWhiteSpace(author) || author.Length > AuthorMaxLength)
        {
            throw new ArgumentException($"Question author must be 1..{AuthorMaxLength} characters.", nameof(author));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Body = body.Trim();
        Industry = industry.Trim();
        Author = author.Trim();
        Status = ForumQuestionStatus.Pending;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the question.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Text of the question.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Industry of the question.</summary>
    public string Industry { get; private set; } = string.Empty;

    /// <summary>Author of the question.</summary>
    public string Author { get; private set; } = string.Empty;

    /// <summary>Moderation state.</summary>
    public ForumQuestionStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Approves the question: it becomes visible on the forum.</summary>
    public void Approve(DateTime updatedAtUtc)
    {
        if (Status != ForumQuestionStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending question can be approved.");
        }

        Status = ForumQuestionStatus.Approved;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Rejects the question.</summary>
    public void Reject(DateTime updatedAtUtc)
    {
        if (Status != ForumQuestionStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending question can be rejected.");
        }

        Status = ForumQuestionStatus.Rejected;
        UpdatedAtUtc = updatedAtUtc;
    }
}

/// <summary>Answer of the executor on the forum question with the usefulness rating.</summary>
public sealed class ForumAnswer
{
    /// <summary>Width of the <c>Author</c> column.</summary>
    public const int AuthorMaxLength = 200;

    /// <summary>Width of the <c>Body</c> column.</summary>
    public const int BodyMaxLength = 4000;

    private ForumAnswer()
    {
    }

    /// <summary>Answers the question.</summary>
    public ForumAnswer(Guid questionId, string author, string body, DateTime createdAtUtc)
    {
        if (questionId == Guid.Empty)
        {
            throw new ArgumentException("Answer must reference a question.", nameof(questionId));
        }

        if (string.IsNullOrWhiteSpace(author) || author.Length > AuthorMaxLength)
        {
            throw new ArgumentException($"Answer author must be 1..{AuthorMaxLength} characters.", nameof(author));
        }

        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"Answer body must be 1..{BodyMaxLength} characters.", nameof(body));
        }

        Id = Guid.NewGuid();
        QuestionId = questionId;
        Author = author.Trim();
        Body = body.Trim();
        UsefulVotes = 0;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Question of the answer.</summary>
    public Guid QuestionId { get; private set; }

    /// <summary>Author of the answer.</summary>
    public string Author { get; private set; } = string.Empty;

    /// <summary>Text of the answer.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>How many readers marked the answer useful.</summary>
    public int UsefulVotes { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Marks the answer useful.</summary>
    public void MarkUseful() => UsefulVotes++;
}
