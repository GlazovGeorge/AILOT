namespace Ailot.Domain;

/// <summary>Lifecycle of one public company analysis.</summary>
public enum CompanyAnalysisStatus
{
    /// <summary>Candidates are found and wait for the visitor's confirmation.</summary>
    Identified,

    /// <summary>The visitor confirmed the company; the background operation is not queued yet.</summary>
    Confirmed,

    /// <summary>The research operation waits in the background queue.</summary>
    Queued,

    /// <summary>The background operation is collecting sources and researching the company.</summary>
    Running,

    /// <summary>The research result is ready and stored in <see cref="CompanyAnalysis.ResultJson"/>.</summary>
    Done,

    /// <summary>The research failed; <see cref="CompanyAnalysis.Error"/> names the reason for the visitor.</summary>
    Failed,
}
