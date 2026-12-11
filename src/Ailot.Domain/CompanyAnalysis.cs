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
}
