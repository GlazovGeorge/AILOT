namespace Ailot.Domain;

/// <summary>State of a micro-task of a starting specialist.</summary>
public enum MicroTaskStatus
{
    Free,
    Work,
    Review,
    Done,
    Returned,
}

/// <summary>
/// A small paid task with a fixed result and acceptance criteria known before the start: the way a
/// starting specialist earns the first accepted work under a mentor's review.
/// </summary>
public sealed class MicroTask
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 300;

    /// <summary>Width of the <c>Result</c> and <c>Criteria</c> columns.</summary>
    public const int TextMaxLength = 2000;

    private MicroTask()
    {
    }

    /// <summary>Creates a free micro-task.</summary>
    public MicroTask(string title, string result, string criteria, long priceKopecks, int days, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Название микрозадачи не может быть пустым.", nameof(title));
        }

        if (priceKopecks < 0)
        {
            throw new ArgumentException("Цена не может быть отрицательной.", nameof(priceKopecks));
        }

        if (days <= 0)
        {
            throw new ArgumentException("Срок должен быть положительным.", nameof(days));
        }

        Id = Guid.NewGuid();
        Title = title.Trim();
        Result = result;
        Criteria = criteria;
        PriceKopecks = priceKopecks;
        Days = days;
        Status = MicroTaskStatus.Free;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Short task title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Fixed result the task must deliver.</summary>
    public string Result { get; private set; } = string.Empty;

    /// <summary>Acceptance criteria, known before the start.</summary>
    public string Criteria { get; private set; } = string.Empty;

    /// <summary>Price in kopecks, paid after the mentor accepts the work.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Deadline in days.</summary>
    public int Days { get; private set; }

    /// <summary>Current state.</summary>
    public MicroTaskStatus Status { get; private set; }

    /// <summary>Name of the starting specialist who took the task.</summary>
    public string? Assignee { get; private set; }

    /// <summary>Mentor's comment when the work was returned.</summary>
    public string? Comment { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Takes a free task into work.</summary>
    public void Take(string assignee, DateTime updatedAtUtc)
    {
        Require(MicroTaskStatus.Free, nameof(Take));
        Assignee = assignee;
        Status = MicroTaskStatus.Work;
    }

    /// <summary>Sends the work to the mentor's review.</summary>
    public void Submit(DateTime updatedAtUtc)
    {
        if (Status is not (MicroTaskStatus.Work or MicroTaskStatus.Returned))
        {
            throw new InvalidOperationException($"Only work in progress can be submitted; the task is {Status}.");
        }

        Status = MicroTaskStatus.Review;
    }

    /// <summary>The mentor accepts the work.</summary>
    public void Accept(DateTime updatedAtUtc)
    {
        Require(MicroTaskStatus.Review, nameof(Accept));
        Status = MicroTaskStatus.Done;
    }

    /// <summary>The mentor returns the work with a comment naming what to fix.</summary>
    public void Return(string comment, DateTime updatedAtUtc)
    {
        Require(MicroTaskStatus.Review, nameof(Return));
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new ArgumentException("Возврат без комментария не даёт понять, что исправить.", nameof(comment));
        }

        Comment = comment.Trim();
        Status = MicroTaskStatus.Returned;
    }

    private void Require(MicroTaskStatus expected, string operation)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException($"{operation} requires {expected}; the task is {Status}.");
        }
    }
}
