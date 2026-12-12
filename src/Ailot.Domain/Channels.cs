namespace Ailot.Domain;

/// <summary>State of the video meeting.</summary>
public enum MeetingStatus
{
    /// <summary>Встреча назначена.</summary>
    Scheduled,

    /// <summary>Встреча завершена, запись доступна.</summary>
    Completed,
}

/// <summary>Video meeting of the deal: the room, the participants and the recording after the meeting.</summary>
public sealed class VideoMeeting
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>DealName</c> column.</summary>
    public const int DealNameMaxLength = 200;

    /// <summary>Width of the <c>Participants</c> column.</summary>
    public const int ParticipantsMaxLength = 500;

    /// <summary>Width of the <c>Url</c> column.</summary>
    public const int UrlMaxLength = 500;

    private VideoMeeting()
    {
    }

    /// <summary>Schedules the meeting.</summary>
    public VideoMeeting(
        string title,
        string dealName,
        string participants,
        DateTime startsAtUtc,
        string joinUrl,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Meeting title must be 1..{TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(dealName) || dealName.Length > DealNameMaxLength)
        {
            throw new ArgumentException($"Meeting deal must be 1..{DealNameMaxLength} characters.", nameof(dealName));
        }

        if (string.IsNullOrWhiteSpace(participants) || participants.Length > ParticipantsMaxLength)
        {
            throw new ArgumentException($"Meeting participants must be 1..{ParticipantsMaxLength} characters.", nameof(participants));
        }

        if (string.IsNullOrWhiteSpace(joinUrl) || joinUrl.Length > UrlMaxLength)
        {
            throw new ArgumentException($"Meeting join url must be 1..{UrlMaxLength} characters.", nameof(joinUrl));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        DealName = dealName.Trim();
        Participants = participants.Trim();
        StartsAtUtc = startsAtUtc;
        JoinUrl = joinUrl.Trim();
        Status = MeetingStatus.Scheduled;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Title of the meeting.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Deal of the meeting.</summary>
    public string DealName { get; private set; } = string.Empty;

    /// <summary>Participants of the meeting.</summary>
    public string Participants { get; private set; } = string.Empty;

    /// <summary>Start of the meeting, UTC.</summary>
    public DateTime StartsAtUtc { get; private set; }

    /// <summary>Room link of the meeting.</summary>
    public string JoinUrl { get; private set; } = string.Empty;

    /// <summary>Link to the recording after the meeting.</summary>
    public string? RecordingUrl { get; private set; }

    /// <summary>State of the meeting.</summary>
    public MeetingStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Completes the meeting and stores the recording link.</summary>
    public void Complete(string recordingUrl, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(recordingUrl) || recordingUrl.Length > UrlMaxLength)
        {
            throw new ArgumentException($"Recording url must be 1..{UrlMaxLength} characters.", nameof(recordingUrl));
        }

        RecordingUrl = recordingUrl.Trim();
        Status = MeetingStatus.Completed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the meeting status.</summary>
    public static string StatusLabel(MeetingStatus status) => status == MeetingStatus.Completed ? "завершена, запись есть" : "назначена";
}

/// <summary>Direction of the bot message.</summary>
public enum BotMessageDirection
{
    /// <summary>Сообщение пользователя боту.</summary>
    Incoming,

    /// <summary>Ответ бота.</summary>
    Outgoing,
}

/// <summary>Subscriber of the platform Telegram bot.</summary>
public sealed class BotSubscriber
{
    /// <summary>Width of the <c>Name</c> column.</summary>
    public const int NameMaxLength = 200;

    /// <summary>Width of the <c>ChatId</c> column.</summary>
    public const int ChatIdMaxLength = 80;

    private BotSubscriber()
    {
    }

    /// <summary>Subscribes the Telegram user to the bot.</summary>
    public BotSubscriber(string name, string chatId, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"Bot subscriber name must be 1..{NameMaxLength} characters.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(chatId) || chatId.Length > ChatIdMaxLength)
        {
            throw new ArgumentException($"Bot chat id must be 1..{ChatIdMaxLength} characters.", nameof(chatId));
        }

        Id = Guid.NewGuid();
        Name = name.Trim();
        ChatId = chatId.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the subscriber.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Telegram chat id of the subscriber.</summary>
    public string ChatId { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Message of the bot dialog.</summary>
public sealed class BotMessage
{
    /// <summary>Width of the <c>Text</c> column.</summary>
    public const int TextMaxLength = 2000;

    private BotMessage()
    {
    }

    /// <summary>Records the message of the dialog.</summary>
    public BotMessage(Guid subscriberId, BotMessageDirection direction, string text, DateTime createdAtUtc)
    {
        if (subscriberId == Guid.Empty)
        {
            throw new ArgumentException("Bot message must reference a subscriber.", nameof(subscriberId));
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > TextMaxLength)
        {
            throw new ArgumentException($"Bot message text must be 1..{TextMaxLength} characters.", nameof(text));
        }

        Id = Guid.NewGuid();
        SubscriberId = subscriberId;
        Direction = direction;
        Text = text.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Subscriber of the message.</summary>
    public Guid SubscriberId { get; private set; }

    /// <summary>Direction of the message.</summary>
    public BotMessageDirection Direction { get; private set; }

    /// <summary>Text of the message.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
