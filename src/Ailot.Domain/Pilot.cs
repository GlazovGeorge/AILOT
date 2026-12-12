namespace Ailot.Domain;

/// <summary>State of a micro-pilot.</summary>
public enum PilotStatus
{
    Draft,
    Running,
    Confirmed,
    Failed,
}

/// <summary>Where the KPI fact came from.</summary>
public enum KpiFactSource
{
    /// <summary>Факт не импортирован.</summary>
    None,

    /// <summary>Метрики внесены вручную.</summary>
    Manual,

    /// <summary>Метрики импортированы из CSV-файла.</summary>
    Csv,

    /// <summary>Метрики получены из API системы заказчика.</summary>
    Api,
}

/// <summary>Direction of the agreed KPI threshold.</summary>
public enum KpiDirection
{
    /// <summary>Не меньше порога (≥).</summary>
    AtLeast,

    /// <summary>Не больше порога (≤).</summary>
    AtMost,
}

/// <summary>
/// A micro-pilot of an executor: what is being tested, the agreed KPI, the executor and the state.
/// The identifier is a random GUID generated in the constructor and also works as the public address.
/// </summary>
public sealed class Pilot
{
    /// <summary>Width of the <c>Title</c> column.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Width of the <c>Kpi</c> column.</summary>
    public const int KpiMaxLength = 300;

    private Pilot()
    {
    }

    /// <summary>Creates a pilot in the <see cref="PilotStatus.Draft"/> state.</summary>
    public Pilot(string title, string kpi, string executorUserId, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Pilot title cannot be empty.", nameof(title));
        }

        if (title.Length > TitleMaxLength)
        {
            throw new ArgumentException($"Pilot title cannot be longer than {TitleMaxLength} characters.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(kpi))
        {
            throw new ArgumentException("Pilot KPI cannot be empty.", nameof(kpi));
        }

        if (kpi.Length > KpiMaxLength)
        {
            throw new ArgumentException($"Pilot KPI cannot be longer than {KpiMaxLength} characters.", nameof(kpi));
        }

        Id = Guid.NewGuid();
        Title = title;
        Kpi = kpi;
        ExecutorUserId = executorUserId;
        Status = PilotStatus.Draft;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    /// <summary>Random public identifier of the pilot.</summary>
    public Guid Id { get; private set; }

    /// <summary>What is being tested.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Agreed KPI shown in the card.</summary>
    public string Kpi { get; private set; } = string.Empty;

    /// <summary>Account of the executor who runs the pilot.</summary>
    public string ExecutorUserId { get; private set; } = string.Empty;

    /// <summary>
    /// Клиентская запись заказчика пилота — <c>null</c>, пока связь не установлена. Поле снимка
    /// имени у пилота нет: заказчик виден только через эту связь.
    /// </summary>
    public int? CustomerId { get; private set; }

    /// <summary>Навигация к клиентской записи заказчика; <c>null</c>, пока связь не установлена.</summary>
    public Customer? Customer { get; private set; }

    /// <summary>
    /// Привязывает пилот к клиентской записи заказчика. Повторная привязка к тому же клиенту
    /// допустима (идемпотентный сид), к другому — нет: заказчик пилота не подменяется.
    /// </summary>
    /// <exception cref="ArgumentNullException">Клиент не указан.</exception>
    /// <exception cref="ArgumentException">Клиентская запись ещё не сохранена (нет идентификатора).</exception>
    /// <exception cref="InvalidOperationException">Пилот уже привязан к другому клиенту.</exception>
    public void AttachCustomer(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (customer.Id <= 0)
        {
            throw new ArgumentException("Клиентская запись должна быть сохранена до привязки пилота.", nameof(customer));
        }

        if (CustomerId is not null && CustomerId != customer.Id)
        {
            throw new InvalidOperationException("Пилот уже привязан к другому клиенту.");
        }

        CustomerId = customer.Id;
        Customer = customer;
    }

    /// <summary>Account of the mentor responsible for a team pilot, if the pilot runs as a team.</summary>
    public string? MentorUserId { get; private set; }

    /// <summary>Name of the starting specialist who does the work under the mentor's review.</summary>
    public string? JuniorName { get; private set; }

    /// <summary>
    /// Assigns the team: the mentor answers for the result of the pilot, the starting specialist does
    /// the work under the mentor's acceptance.
    /// </summary>
    public void AssignTeam(string mentorUserId, string juniorName)
    {
        if (string.IsNullOrWhiteSpace(mentorUserId) || string.IsNullOrWhiteSpace(juniorName))
        {
            throw new ArgumentException("Team pilot requires both a mentor and a starting specialist.");
        }

        MentorUserId = mentorUserId.Trim();
        JuniorName = juniorName.Trim();
    }

    /// <summary>Current state.</summary>
    public PilotStatus Status { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Last state change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Moves the draft pilot to the running state.</summary>
    public void Start(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Draft)
        {
            throw new InvalidOperationException($"Only a draft pilot can start; the pilot is {Status}.");
        }

        Status = PilotStatus.Running;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Stages of a pilot: data preparation, setup, synthetic test, live traffic and KPI measurement.</summary>
    public const int StageCount = 5;

    /// <summary>Number of finished stages, from 0 to <see cref="StageCount"/>.</summary>
    public int StagesDone { get; private set; }

    /// <summary>Baseline measurement before the pilot: metrics and how they were obtained.</summary>
    public string? Baseline { get; private set; }

    /// <summary>Records the baseline; without it the KPI fact cannot be judged.</summary>
    public void SetBaseline(string baseline)
    {
        if (string.IsNullOrWhiteSpace(baseline))
        {
            throw new ArgumentException("Baseline не может быть пустым.", nameof(baseline));
        }

        Baseline = baseline.Trim();
    }

    /// <summary>Marks the next stage as finished; only a running pilot has stages.</summary>
    public void AdvanceStage(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot has stages; the pilot is {Status}.");
        }

        if (StagesDone >= StageCount)
        {
            throw new InvalidOperationException("All stages of the pilot are already finished.");
        }

        StagesDone++;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Confirms the result of the running pilot.</summary>
    public void Confirm(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot can be confirmed; the pilot is {Status}.");
        }

        CustomerConfirmedAtUtc ??= updatedAtUtc;
        ExecutorConfirmedAtUtc ??= updatedAtUtc;
        Status = PilotStatus.Confirmed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Moment the customer signed the KPI result, if signed.</summary>
    public DateTime? CustomerConfirmedAtUtc { get; private set; }

    /// <summary>Moment the executor signed the KPI result, if signed.</summary>
    public DateTime? ExecutorConfirmedAtUtc { get; private set; }

    /// <summary>Customer signs the KPI result; the pilot is confirmed once both sides signed.</summary>
    public void ConfirmByCustomer(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot can be confirmed; the pilot is {Status}.");
        }

        CustomerConfirmedAtUtc = updatedAtUtc;
        CompleteWhenBothSigned(updatedAtUtc);
    }

    /// <summary>Executor signs the KPI result; the pilot is confirmed once both sides signed.</summary>
    public void ConfirmByExecutor(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot can be confirmed; the pilot is {Status}.");
        }

        ExecutorConfirmedAtUtc = updatedAtUtc;
        CompleteWhenBothSigned(updatedAtUtc);
    }

    /// <summary>The KPI was not reached; the money goes back to the customer.</summary>
    public void Fail(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot can fail; the pilot is {Status}.");
        }

        Status = PilotStatus.Failed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Warranty window after the confirmed pilot, in days; zero when the pilot has no warranty.</summary>
    public int WarrantyDays { get; private set; }
    /// <summary>End of the warranty window, UTC, if the warranty has started.</summary>
    public DateTime? WarrantyEndsAtUtc { get; private set; }

    /// <summary>Moment the customer claimed the warranty, UTC.</summary>
    public DateTime? WarrantyClaimedAtUtc { get; private set; }

    /// <summary>KPI fact imported from the customer's data, if imported.</summary>
    public decimal? KpiFactValue { get; private set; }

    /// <summary>Agreed KPI threshold, if agreed.</summary>
    public decimal? KpiThresholdValue { get; private set; }

    /// <summary>Direction of the threshold comparison.</summary>
    public KpiDirection KpiThresholdDirection { get; private set; } = KpiDirection.AtLeast;

    /// <summary>Where the KPI fact came from.</summary>
    public KpiFactSource KpiFactSource { get; private set; } = KpiFactSource.None;

    /// <summary>Moment the KPI fact was imported, UTC.</summary>
    public DateTime? KpiFactImportedAtUtc { get; private set; }

    /// <summary>Moment both signatures were set from the imported data, UTC.</summary>
    public DateTime? KpiAcceptedByDataAtUtc { get; private set; }

    /// <summary>Width of the <c>PlaybookCode</c> column.</summary>
    public const int PlaybookCodeMaxLength = 40;

    /// <summary>Code of the implementation playbook the pilot was started from, if any.</summary>
    public string? PlaybookCode { get; private set; }

    /// <summary>Moment the playbook was applied, UTC.</summary>
    public DateTime? PlaybookAppliedAtUtc { get; private set; }

    /// <summary>Width of the <c>SyntheticDatasetCode</c> column.</summary>
    public const int SyntheticDatasetCodeMaxLength = 40;

    /// <summary>Code of the synthetic dataset chosen for the pilot demo, if any.</summary>
    public string? SyntheticDatasetCode { get; private set; }

    /// <summary>
    /// Chooses the synthetic dataset for the pilot demo: the pilot runs on anonymized rows instead of
    /// the customer's data until the customer connects its own source.
    /// </summary>
    public void ChooseSyntheticDataset(string code, DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Draft)
        {
            throw new InvalidOperationException($"The dataset is chosen before the pilot starts; the pilot is {Status}.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Dataset code cannot be empty.", nameof(code));
        }

        if (code.Length > SyntheticDatasetCodeMaxLength)
        {
            throw new ArgumentException($"Dataset code cannot be longer than {SyntheticDatasetCodeMaxLength} characters.", nameof(code));
        }

        SyntheticDatasetCode = code.Trim();
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Starts a new pilot from an implementation playbook: the template brings the stages, the roles
    /// and the artifacts of the rollout, the pilot keeps the code of the template it came from.
    /// </summary>
    public void ApplyPlaybook(string code, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Playbook code cannot be empty.", nameof(code));
        }

        if (code.Length > PlaybookCodeMaxLength)
        {
            throw new ArgumentException($"Playbook code cannot be longer than {PlaybookCodeMaxLength} characters.", nameof(code));
        }

        if (Status != PilotStatus.Draft)
        {
            throw new InvalidOperationException($"A playbook is applied to a new pilot; the pilot is {Status}.");
        }

        PlaybookCode = code.Trim();
        PlaybookAppliedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>True when the imported fact meets the agreed threshold.</summary>
    public bool IsKpiReached => KpiFactValue is { } fact
        && KpiThresholdValue is { } threshold
        && (KpiThresholdDirection == KpiDirection.AtLeast ? fact >= threshold : fact <= threshold);

    /// <summary>Agrees the KPI threshold with its comparison direction.</summary>
    public void SetKpiThreshold(decimal value, KpiDirection direction, DateTime updatedAtUtc)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "KPI threshold cannot be negative.");
        }

        KpiThresholdValue = value;
        KpiThresholdDirection = direction;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>Imports the KPI fact from the customer's data source.</summary>
    public void ImportKpiFact(decimal value, KpiFactSource source, DateTime updatedAtUtc)
    {
        if (Status is not (PilotStatus.Running or PilotStatus.Confirmed))
        {
            throw new InvalidOperationException($"KPI fact can be imported only for a running or confirmed pilot; the pilot is {Status}.");
        }

        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "KPI fact cannot be negative.");
        }

        if (source == KpiFactSource.None)
        {
            throw new ArgumentException("KPI fact source must be known.", nameof(source));
        }

        KpiFactValue = value;
        KpiFactSource = source;
        KpiFactImportedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>
    /// Auto acceptance by data: the imported fact meets the threshold, so both signatures are set from
    /// the data source instead of being collected manually.
    /// </summary>
    public void AutoAcceptKpi(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Running)
        {
            throw new InvalidOperationException($"Only a running pilot can be accepted; the pilot is {Status}.");
        }

        if (!IsKpiReached)
        {
            throw new InvalidOperationException("The imported KPI fact does not meet the agreed threshold.");
        }

        CustomerConfirmedAtUtc = updatedAtUtc;
        ExecutorConfirmedAtUtc = updatedAtUtc;
        KpiAcceptedByDataAtUtc = updatedAtUtc;
        Status = PilotStatus.Confirmed;
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>True when the pilot is confirmed and the warranty window is still open.</summary>
    public bool IsWarrantyActive(DateTime atUtc) =>
        Status == PilotStatus.Confirmed && WarrantyEndsAtUtc is not null && WarrantyEndsAtUtc > atUtc;

    /// <summary>
    /// Starts the warranty window of a confirmed pilot: during the window the executor has to bring
    /// the result to the agreed KPI.
    /// </summary>
    public void StartWarranty(int days, DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Confirmed)
        {
            throw new InvalidOperationException($"The warranty starts only after the result is confirmed; the pilot is {Status}.");
        }

        if (days is <= 0 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Warranty must last from 1 to 365 days.");
        }

        WarrantyDays = days;
        WarrantyEndsAtUtc = updatedAtUtc.AddDays(days);
        UpdatedAtUtc = updatedAtUtc;
    }

    /// <summary>The customer claims the warranty: the executor must bring the result to the agreed KPI.</summary>
    public void ClaimWarranty(DateTime updatedAtUtc)
    {
        if (Status != PilotStatus.Confirmed || WarrantyEndsAtUtc is null)
        {
            throw new InvalidOperationException("There is no warranty to claim: the pilot is not confirmed or has no warranty.");
        }

        if (updatedAtUtc > WarrantyEndsAtUtc.Value)
        {
            throw new InvalidOperationException("The warranty window is over.");
        }

        if (WarrantyClaimedAtUtc is not null)
        {
            throw new InvalidOperationException("The warranty is already claimed.");
        }

        WarrantyClaimedAtUtc = updatedAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    private void CompleteWhenBothSigned(DateTime updatedAtUtc)
    {
        if (CustomerConfirmedAtUtc is not null && ExecutorConfirmedAtUtc is not null)
        {
            Status = PilotStatus.Confirmed;
            UpdatedAtUtc = updatedAtUtc;
        }
    }
}
