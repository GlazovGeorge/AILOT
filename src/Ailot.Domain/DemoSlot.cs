namespace Ailot.Domain;

/// <summary>Kind of a bookable slot.</summary>
public enum DemoSlotKind
{
    /// <summary>Демонстрация решения.</summary>
    Demo,

    /// <summary>Интервью с исполнителем.</summary>
    Interview,
}

/// <summary>State of a bookable slot.</summary>
public enum DemoSlotStatus
{
    /// <summary>Слот свободен.</summary>
    Free,

    /// <summary>Слот забронирован.</summary>
    Booked,
}

/// <summary>
/// Bookable slot of the executor calendar: a demo or an interview at a fixed time. The customer books a
/// free slot from the executor card; the booking is visible to both sides and the slot stays in the
/// calendar history.
/// </summary>
public sealed class DemoSlot
{
    /// <summary>Width of the <c>ExecutorName</c> column.</summary>
    public const int ExecutorNameMaxLength = 200;

    /// <summary>Width of the <c>CustomerName</c> column.</summary>
    public const int CustomerNameMaxLength = 300;

    private DemoSlot()
    {
    }

    /// <summary>Creates a free slot of the executor calendar.</summary>
    public DemoSlot(string executorName, DemoSlotKind kind, DateTime startsAtUtc, int durationMinutes)
    {
        if (string.IsNullOrWhiteSpace(executorName))
        {
            throw new ArgumentException("Slot executor cannot be empty.", nameof(executorName));
        }

        if (executorName.Length > ExecutorNameMaxLength)
        {
            throw new ArgumentException($"Executor name cannot be longer than {ExecutorNameMaxLength} characters.", nameof(executorName));
        }

        if (durationMinutes is < 15 or > 480)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMinutes), "Slot duration must be between 15 and 480 minutes.");
        }

        Id = Guid.NewGuid();
        ExecutorName = executorName.Trim();
        Kind = kind;
        StartsAtUtc = startsAtUtc;
        DurationMinutes = durationMinutes;
        Status = DemoSlotStatus.Free;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Name of the executor who owns the slot.</summary>
    public string ExecutorName { get; private set; } = string.Empty;

    /// <summary>Kind of the slot.</summary>
    public DemoSlotKind Kind { get; private set; }

    /// <summary>Start of the slot, UTC.</summary>
    public DateTime StartsAtUtc { get; private set; }

    /// <summary>Duration of the slot in minutes.</summary>
    public int DurationMinutes { get; private set; }

    /// <summary>Current state.</summary>
    public DemoSlotStatus Status { get; private set; }

    /// <summary>Customer who booked the slot, if booked.</summary>
    public string? CustomerName { get; private set; }

    /// <summary>Moment of the booking, UTC.</summary>
    public DateTime? BookedAtUtc { get; private set; }

    /// <summary>End of the slot, UTC.</summary>
    public DateTime EndsAtUtc => StartsAtUtc.AddMinutes(DurationMinutes);

    /// <summary>The customer books the free slot.</summary>
    public void Book(string customerName, DateTime bookedAtUtc)
    {
        if (Status == DemoSlotStatus.Booked)
        {
            throw new InvalidOperationException("The slot is already booked.");
        }

        if (string.IsNullOrWhiteSpace(customerName))
        {
            throw new ArgumentException("Customer name cannot be empty.", nameof(customerName));
        }

        if (customerName.Length > CustomerNameMaxLength)
        {
            throw new ArgumentException($"Customer name cannot be longer than {CustomerNameMaxLength} characters.", nameof(customerName));
        }

        CustomerName = customerName.Trim();
        Status = DemoSlotStatus.Booked;
        BookedAtUtc = bookedAtUtc;
    }

    /// <summary>Cancels the booking and frees the slot again.</summary>
    public void Cancel()
    {
        if (Status != DemoSlotStatus.Booked)
        {
            throw new InvalidOperationException("The slot is not booked.");
        }

        CustomerName = null;
        BookedAtUtc = null;
        Status = DemoSlotStatus.Free;
    }

    /// <summary>Human label of the slot kind.</summary>
    public static string KindLabel(DemoSlotKind kind) => kind == DemoSlotKind.Interview ? "интервью" : "демо";

    /// <summary>Human label of the slot state.</summary>
    public static string StatusLabel(DemoSlotStatus status) => status == DemoSlotStatus.Booked ? "забронирован" : "свободен";
}
