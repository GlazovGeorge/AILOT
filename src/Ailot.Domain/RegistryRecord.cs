namespace Ailot.Domain;

/// <summary>Kind of the subject of a registry record.</summary>
public enum RegistrySubjectKind
{
    /// <summary>Исполнитель.</summary>
    Executor,

    /// <summary>Заказчик.</summary>
    Customer,

    /// <summary>Пользователь платформы.</summary>
    User,
}

/// <summary>State of a registry record.</summary>
public enum RegistryRecordStatus
{
    /// <summary>Запись действует.</summary>
    Active,

    /// <summary>Запись снята по условиям реестра.</summary>
    Removed,
}

/// <summary>
/// Record of the registry of bad actors: the subject, the reason and the term, the right of reply and
/// the conditions of removal. A removed record stays in the history with the removal reason.
/// </summary>
public sealed class RegistryRecord
{
    /// <summary>Width of the <c>SubjectName</c> column.</summary>
    public const int SubjectNameMaxLength = 300;

    /// <summary>Width of the <c>Reason</c> column.</summary>
    public const int ReasonMaxLength = 1000;

    /// <summary>Width of the <c>Response</c> column.</summary>
    public const int ResponseMaxLength = 2000;

    /// <summary>Width of the <c>RemovalReason</c> column.</summary>
    public const int RemovalReasonMaxLength = 300;

    private RegistryRecord()
    {
    }

    /// <summary>Adds the record to the registry with the removal term.</summary>
    public RegistryRecord(
        RegistrySubjectKind subjectKind,
        string subjectName,
        string reason,
        int removalMonths,
        DateTime publishedAtUtc)
    {
        if (removalMonths is < 1 or > 60)
        {
            throw new ArgumentOutOfRangeException(nameof(removalMonths), "Removal term must be between 1 and 60 months.");
        }

        Id = Guid.NewGuid();
        SubjectKind = subjectKind;
        SubjectName = Require(subjectName, SubjectNameMaxLength, nameof(subjectName));
        Reason = Require(reason, ReasonMaxLength, nameof(reason));
        Status = RegistryRecordStatus.Active;
        PublishedAtUtc = publishedAtUtc;
        RemovalEligibleAtUtc = publishedAtUtc.AddMonths(removalMonths);
        UpdatedAtUtc = publishedAtUtc;
    }

    /// <summary>Identifier in the database.</summary>
    public Guid Id { get; private set; }

    /// <summary>Kind of the subject.</summary>
    public RegistrySubjectKind SubjectKind { get; private set; }

    /// <summary>Name of the subject as shown in the registry.</summary>
    public string SubjectName { get; private set; } = string.Empty;

    /// <summary>Why the subject was added.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Current state.</summary>
    public RegistryRecordStatus Status { get; private set; }

    /// <summary>Moment the record was published, UTC.</summary>
    public DateTime PublishedAtUtc { get; private set; }

    /// <summary>Moment from which the record can be removed, UTC.</summary>
    public DateTime RemovalEligibleAtUtc { get; private set; }

    /// <summary>Response of the subject, if published.</summary>
    public string? Response { get; private set; }

    /// <summary>Moment the response was published, UTC.</summary>
    public DateTime? RespondedAtUtc { get; private set; }

    /// <summary>Reason of the removal, if the record is removed.</summary>
    public string? RemovalReason { get; private set; }

    /// <summary>Moment the record was removed, UTC.</summary>
    public DateTime? RemovedAtUtc { get; private set; }

    /// <summary>Moment of the last change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>The subject publishes its answer in the registry.</summary>
    public void Respond(string response, DateTime updatedAtUtc)
    {
        if (Status == RegistryRecordStatus.Removed)
        {
            throw new InvalidOperationException("A removed record cannot be answered.");
        }

        if (!string.IsNullOrWhiteSpace(Response))
        {
            throw new InvalidOperationException("The subject already answered this record.");
        }

        Response = Require(response, ResponseMaxLength, nameof(response));
        RespondedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Removes the record under the conditions of the registry.</summary>
    public void Remove(string reason, DateTime removedAtUtc)
    {
        if (Status == RegistryRecordStatus.Removed)
        {
            throw new InvalidOperationException("The record is already removed.");
        }

        RemovalReason = Require(reason, RemovalReasonMaxLength, nameof(reason));
        Status = RegistryRecordStatus.Removed;
        RemovedAtUtc = removedAtUtc;
        UpdatedAtUtc = removedAtUtc;
    }

    /// <summary>True when the removal term is over and the record can be removed.</summary>
    public bool CanBeRemoved(DateTime atUtc) => Status == RegistryRecordStatus.Active && atUtc >= RemovalEligibleAtUtc;

    /// <summary>Human label of the subject kind.</summary>
    public static string SubjectLabel(RegistrySubjectKind kind) => kind switch
    {
        RegistrySubjectKind.Executor => "исполнитель",
        RegistrySubjectKind.Customer => "заказчик",
        _ => "пользователь",
    };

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
