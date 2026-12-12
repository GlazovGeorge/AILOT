namespace Ailot.Domain;

/// <summary>Thread of the built-in chat: the customer and the executor talk about the task or the pilot.</summary>
public sealed class ChatThread
{
    /// <summary>Width of the <c>DealName</c> column.</summary>
    public const int DealNameMaxLength = 200;

    /// <summary>Width of the <c>CustomerName</c> column.</summary>
    public const int PartyMaxLength = 200;

    private ChatThread()
    {
    }

    /// <summary>Opens the chat thread for the deal.</summary>
    public ChatThread(string dealName, string customerName, string executorName, Guid? pilotId, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(dealName) || dealName.Length > DealNameMaxLength)
        {
            throw new ArgumentException($"Chat deal name must be 1..{DealNameMaxLength} characters.", nameof(dealName));
        }

        if (string.IsNullOrWhiteSpace(customerName) || customerName.Length > PartyMaxLength)
        {
            throw new ArgumentException($"Chat customer must be 1..{PartyMaxLength} characters.", nameof(customerName));
        }

        if (string.IsNullOrWhiteSpace(executorName) || executorName.Length > PartyMaxLength)
        {
            throw new ArgumentException($"Chat executor must be 1..{PartyMaxLength} characters.", nameof(executorName));
        }

        Id = Guid.NewGuid();
        DealName = dealName.Trim();
        CustomerName = customerName.Trim();
        ExecutorName = executorName.Trim();
        PilotId = pilotId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Deal of the chat.</summary>
    public string DealName { get; private set; } = string.Empty;

    /// <summary>Customer of the chat.</summary>
    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>Executor of the chat.</summary>
    public string ExecutorName { get; private set; } = string.Empty;

    /// <summary>Pilot the chat is attached to, if any.</summary>
    public Guid? PilotId { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last message, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Marks the thread as updated by the message.</summary>
    public void Touch(DateTime updatedAtUtc) => UpdatedAtUtc = updatedAtUtc;
}

/// <summary>Message of the chat thread with the optional attachment name.</summary>
public sealed class ChatMessage
{
    /// <summary>Width of the <c>Author</c> column.</summary>
    public const int AuthorMaxLength = 200;

    /// <summary>Width of the <c>Text</c> column.</summary>
    public const int TextMaxLength = 2000;

    /// <summary>Width of the <c>AttachmentName</c> column.</summary>
    public const int AttachmentMaxLength = 200;

    private ChatMessage()
    {
    }

    /// <summary>Sends the message to the thread.</summary>
    public ChatMessage(Guid threadId, string author, string text, string? attachmentName, DateTime createdAtUtc)
    {
        if (threadId == Guid.Empty)
        {
            throw new ArgumentException("Message must reference a thread.", nameof(threadId));
        }

        if (string.IsNullOrWhiteSpace(author) || author.Length > AuthorMaxLength)
        {
            throw new ArgumentException($"Message author must be 1..{AuthorMaxLength} characters.", nameof(author));
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > TextMaxLength)
        {
            throw new ArgumentException($"Message text must be 1..{TextMaxLength} characters.", nameof(text));
        }

        if (attachmentName is not null && attachmentName.Length > AttachmentMaxLength)
        {
            throw new ArgumentException($"Attachment name cannot be longer than {AttachmentMaxLength} characters.", nameof(attachmentName));
        }

        Id = Guid.NewGuid();
        ThreadId = threadId;
        Author = author.Trim();
        Text = text.Trim();
        AttachmentName = string.IsNullOrWhiteSpace(attachmentName) ? null : attachmentName.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Thread of the message.</summary>
    public Guid ThreadId { get; private set; }

    /// <summary>Author of the message.</summary>
    public string Author { get; private set; } = string.Empty;

    /// <summary>Text of the message.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Name of the attached file, if any (the file itself is not stored in the prototype).</summary>
    public string? AttachmentName { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}

/// <summary>Channel of the operator inbox.</summary>
public enum InboxChannel
{
    /// <summary>Встроенный чат.</summary>
    Chat,

    /// <summary>Почта.</summary>
    Email,

    /// <summary>Telegram.</summary>
    Telegram,

    /// <summary>Партнёрский канал.</summary>
    Partner,
}

/// <summary>State of the inbox item.</summary>
public enum InboxStatus
{
    /// <summary>Новое обращение.</summary>
    New,

    /// <summary>Взято в работу.</summary>
    InProgress,

    /// <summary>Решено.</summary>
    Resolved,
}

/// <summary>
/// Unified inbox item: the request from the chat, the mail, the Telegram or the partner channel with the
/// assignment to the operator and the reply.
/// </summary>
public sealed class InboxItem
{
    /// <summary>Width of the <c>Contact</c> column.</summary>
    public const int ContactMaxLength = 200;

    /// <summary>Width of the <c>Subject</c> column.</summary>
    public const int SubjectMaxLength = 300;

    /// <summary>Width of the <c>Body</c> column.</summary>
    public const int BodyMaxLength = 2000;

    /// <summary>Width of the <c>AssignedTo</c> column.</summary>
    public const int AssignedToMaxLength = 200;

    private InboxItem()
    {
    }

    /// <summary>Creates the inbox item.</summary>
    public InboxItem(InboxChannel channel, string contact, string subject, string body, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(contact) || contact.Length > ContactMaxLength)
        {
            throw new ArgumentException($"Inbox contact must be 1..{ContactMaxLength} characters.", nameof(contact));
        }

        if (string.IsNullOrWhiteSpace(subject) || subject.Length > SubjectMaxLength)
        {
            throw new ArgumentException($"Inbox subject must be 1..{SubjectMaxLength} characters.", nameof(subject));
        }

        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength)
        {
            throw new ArgumentException($"Inbox body must be 1..{BodyMaxLength} characters.", nameof(body));
        }

        Id = Guid.NewGuid();
        Channel = channel;
        Contact = contact.Trim();
        Subject = subject.Trim();
        Body = body.Trim();
        Status = InboxStatus.New;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Channel of the request.</summary>
    public InboxChannel Channel { get; private set; }

    /// <summary>Contact of the request.</summary>
    public string Contact { get; private set; } = string.Empty;

    /// <summary>Subject of the request.</summary>
    public string Subject { get; private set; } = string.Empty;

    /// <summary>Text of the request.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>State of the request.</summary>
    public InboxStatus Status { get; private set; }

    /// <summary>Operator the request is assigned to, if any.</summary>
    public string? AssignedTo { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Assigns the request to the operator and takes it into work.</summary>
    public void Assign(string operatorName, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(operatorName) || operatorName.Length > AssignedToMaxLength)
        {
            throw new ArgumentException($"Operator name must be 1..{AssignedToMaxLength} characters.", nameof(operatorName));
        }

        AssignedTo = operatorName.Trim();
        Status = InboxStatus.InProgress;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Marks the request resolved.</summary>
    public void Resolve(DateTime updatedAtUtc)
    {
        Status = InboxStatus.Resolved;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Human label of the channel.</summary>
    public static string ChannelLabel(InboxChannel channel) => channel switch
    {
        InboxChannel.Email => "почта",
        InboxChannel.Telegram => "Telegram",
        InboxChannel.Partner => "партнёр",
        _ => "чат",
    };

    /// <summary>Human label of the status.</summary>
    public static string StatusLabel(InboxStatus status) => status switch
    {
        InboxStatus.InProgress => "в работе",
        InboxStatus.Resolved => "решено",
        _ => "новое",
    };
}

/// <summary>Reply of the operator to the inbox item.</summary>
public sealed class InboxReply
{
    /// <summary>Width of the <c>Author</c> column.</summary>
    public const int AuthorMaxLength = 200;

    /// <summary>Width of the <c>Text</c> column.</summary>
    public const int TextMaxLength = 2000;

    private InboxReply()
    {
    }

    /// <summary>Creates the reply of the operator.</summary>
    public InboxReply(Guid itemId, string author, string text, DateTime createdAtUtc)
    {
        if (itemId == Guid.Empty)
        {
            throw new ArgumentException("Reply must reference an inbox item.", nameof(itemId));
        }

        if (string.IsNullOrWhiteSpace(author) || author.Length > AuthorMaxLength)
        {
            throw new ArgumentException($"Reply author must be 1..{AuthorMaxLength} characters.", nameof(author));
        }

        if (string.IsNullOrWhiteSpace(text) || text.Length > TextMaxLength)
        {
            throw new ArgumentException($"Reply text must be 1..{TextMaxLength} characters.", nameof(text));
        }

        Id = Guid.NewGuid();
        ItemId = itemId;
        Author = author.Trim();
        Text = text.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Item of the reply.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>Author of the reply.</summary>
    public string Author { get; private set; } = string.Empty;

    /// <summary>Text of the reply.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
