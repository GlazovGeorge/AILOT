namespace Ailot.Domain;

/// <summary>
/// One public analysis session: what the visitor typed, the candidates found for it, the company the
/// visitor confirmed and, finally, the research result. The database identifier is a random GUID and is
/// also the public address of the session — knowing it is the access right, so it is generated in the
/// constructor, before the first save, and never derived from the input.
/// </summary>
public sealed class CompanyAnalysis
{
    /// <summary>
    /// Width of the <c>InputText</c> column. A storage cap, not the visible input limit: the scenario
    /// settings decide how many characters the form accepts, this constant only bounds the column and
    /// can change only together with a migration.
    /// </summary>
    public const int InputTextMaxLength = 500;

    /// <summary>Width of the <c>Error</c> column: a sentence for the visitor, not a stack trace.</summary>
    public const int ErrorMaxLength = 1000;

    private CompanyAnalysis()
    {
    }

    /// <summary>Creates an analysis in the <see cref="CompanyAnalysisStatus.Identified"/> state.</summary>
    /// <param name="inputText">What the visitor typed, already trimmed.</param>
    /// <param name="inputKind">How the input was recognized.</param>
    /// <param name="candidatesJson">JSON array of the candidates found for the input.</param>
    /// <param name="createdAtUtc">Creation moment, UTC.</param>
    /// <param name="retention">How long the session is kept; the expiry moment is creation plus retention.</param>
    /// <exception cref="ArgumentException">The input, the candidates or the retention is invalid.</exception>
    public CompanyAnalysis(
        string inputText,
        CompanyInputKind inputKind,
        string candidatesJson,
        DateTime createdAtUtc,
        TimeSpan retention)
    {
        if (string.IsNullOrWhiteSpace(inputText))
        {
            throw new ArgumentException("Input text cannot be empty.", nameof(inputText));
        }

        if (inputText.Length > InputTextMaxLength)
        {
            throw new ArgumentException(
                $"Input text cannot be longer than {InputTextMaxLength} characters.", nameof(inputText));
        }

        if (string.IsNullOrWhiteSpace(candidatesJson))
        {
            throw new ArgumentException("Candidates JSON cannot be empty.", nameof(candidatesJson));
        }

        if (retention <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retention), "Retention must be positive.");
        }

        Id = Guid.NewGuid();
        InputText = inputText;
        InputKind = inputKind;
        CandidatesJson = candidatesJson;
        Status = CompanyAnalysisStatus.Identified;
        Progress = 0;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
        ExpiresAtUtc = createdAtUtc + retention;
    }

    /// <summary>Random public identifier of the session, also its address.</summary>
    public Guid Id { get; private set; }

    /// <summary>What the visitor typed, trimmed to <see cref="InputTextMaxLength"/>.</summary>
    public string InputText { get; private set; } = string.Empty;

    /// <summary>How the input was recognized by the parser.</summary>
    public CompanyInputKind InputKind { get; private set; }

    /// <summary>JSON array of the candidates found for the input.</summary>
    public string CandidatesJson { get; private set; } = string.Empty;

    /// <summary>JSON object of the company the visitor confirmed; <c>null</c> until confirmation.</summary>
    public string? ConfirmedCompanyJson { get; private set; }

    /// <summary>JSON object with the research result; <c>null</c> until the analysis is done.</summary>
    public string? ResultJson { get; private set; }

    /// <summary>Current state of the session.</summary>
    public CompanyAnalysisStatus Status { get; private set; }

    /// <summary>Progress of the background research, 0–100.</summary>
    public int Progress { get; private set; }

    /// <summary>Reason shown to the visitor when the state is <see cref="CompanyAnalysisStatus.Failed"/>.</summary>
    public string? Error { get; private set; }

    /// <summary>Creation moment, UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Last state change, UTC.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Moment after which the session is deleted and not served, UTC.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Records the company the visitor confirmed and moves the session to <see cref="CompanyAnalysisStatus.Confirmed"/>.</summary>
    /// <param name="confirmedCompanyJson">JSON object of the confirmed company.</param>
    /// <param name="updatedAtUtc">Moment of the change, UTC.</param>
    /// <exception cref="ArgumentException">The company JSON is empty.</exception>
    /// <exception cref="InvalidOperationException">The session is not in the Identified state.</exception>
    public void Confirm(string confirmedCompanyJson, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(confirmedCompanyJson))
        {
            throw new ArgumentException("Confirmed company JSON cannot be empty.", nameof(confirmedCompanyJson));
        }

        RequireStatus(CompanyAnalysisStatus.Identified, nameof(Confirm));
        ConfirmedCompanyJson = confirmedCompanyJson;
        Status = CompanyAnalysisStatus.Confirmed;
        Touch(updatedAtUtc);
    }

    /// <summary>Moves the confirmed session to the background queue.</summary>
    /// <exception cref="InvalidOperationException">The session is not in the Confirmed state.</exception>
    public void Queue(DateTime updatedAtUtc)
    {
        RequireStatus(CompanyAnalysisStatus.Confirmed, nameof(Queue));
        Status = CompanyAnalysisStatus.Queued;
        Progress = 0;
        Touch(updatedAtUtc);
    }

    /// <summary>Marks the queued session as being researched.</summary>
    /// <exception cref="InvalidOperationException">The session is not in the Queued state.</exception>
    public void Start(DateTime updatedAtUtc)
    {
        RequireStatus(CompanyAnalysisStatus.Queued, nameof(Start));
        Status = CompanyAnalysisStatus.Running;
        Progress = 0;
        Touch(updatedAtUtc);
    }

    /// <summary>Reports research progress, 0–100.</summary>
    /// <param name="progress">Percentage; values outside 0–100 are clamped.</param>
    /// <param name="updatedAtUtc">Moment of the change, UTC.</param>
    /// <exception cref="InvalidOperationException">The session is not in the Running state.</exception>
    public void ReportProgress(int progress, DateTime updatedAtUtc)
    {
        RequireStatus(CompanyAnalysisStatus.Running, nameof(ReportProgress));
        Progress = Math.Clamp(progress, 0, 100);
        Touch(updatedAtUtc);
    }

    /// <summary>Stores the research result and finishes the session.</summary>
    /// <param name="resultJson">JSON object with the research result.</param>
    /// <param name="updatedAtUtc">Moment of the change, UTC.</param>
    /// <exception cref="ArgumentException">The result JSON is empty.</exception>
    /// <exception cref="InvalidOperationException">The session is not in the Running state.</exception>
    public void Complete(string resultJson, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(resultJson))
        {
            throw new ArgumentException("Result JSON cannot be empty.", nameof(resultJson));
        }

        RequireStatus(CompanyAnalysisStatus.Running, nameof(Complete));
        ResultJson = resultJson;
        Status = CompanyAnalysisStatus.Done;
        Progress = 100;
        Touch(updatedAtUtc);
    }

    /// <summary>Fails the session with a sentence the visitor can read.</summary>
    /// <param name="error">Reason for the visitor; not a stack trace.</param>
    /// <param name="updatedAtUtc">Moment of the change, UTC.</param>
    /// <exception cref="ArgumentException">The error is empty or longer than <see cref="ErrorMaxLength"/>.</exception>
    /// <exception cref="InvalidOperationException">The session is already finished.</exception>
    public void Fail(string error, DateTime updatedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(error))
        {
            throw new ArgumentException("Error text cannot be empty.", nameof(error));
        }

        if (error.Length > ErrorMaxLength)
        {
            throw new ArgumentException($"Error text cannot be longer than {ErrorMaxLength} characters.", nameof(error));
        }

        if (Status is not (CompanyAnalysisStatus.Queued or CompanyAnalysisStatus.Running))
        {
            throw new InvalidOperationException(
                $"Only a queued or running analysis can fail; the session is {Status}.");
        }

        Error = error;
        Status = CompanyAnalysisStatus.Failed;
        Touch(updatedAtUtc);
    }

    /// <summary>Puts a failed session back into the queue and clears the previous result.</summary>
    /// <exception cref="InvalidOperationException">The session is not in the Failed state.</exception>
    public void Retry(DateTime updatedAtUtc)
    {
        RequireStatus(CompanyAnalysisStatus.Failed, nameof(Retry));
        Status = CompanyAnalysisStatus.Queued;
        Progress = 0;
        Error = null;
        ResultJson = null;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Puts the session into the Running state for a started or restarted research operation and clears
    /// the previous result, error and progress, so a repeated background run cannot keep a stale answer
    /// or double the work.
    /// </summary>
    /// <exception cref="InvalidOperationException">The session is still being identified or confirmed.</exception>
    public void BeginResearch(DateTime updatedAtUtc)
    {
        if (Status is not (CompanyAnalysisStatus.Queued or CompanyAnalysisStatus.Running or
            CompanyAnalysisStatus.Failed or CompanyAnalysisStatus.Done))
        {
            throw new InvalidOperationException(
                $"A research run requires Queued, Running, Failed or Done; the session is {Status}.");
        }

        ResultJson = null;
        Error = null;
        Progress = 0;
        Status = CompanyAnalysisStatus.Running;
        Touch(updatedAtUtc);
    }

    private void RequireStatus(CompanyAnalysisStatus expected, string operation)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException(
                $"{operation} requires the {expected} state; the session is {Status}.");
        }
    }

    private void Touch(DateTime updatedAtUtc)
    {
        UpdatedAtUtc = updatedAtUtc;
    }
}
