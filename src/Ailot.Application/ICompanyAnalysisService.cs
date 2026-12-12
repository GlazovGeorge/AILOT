using Ailot.Domain;

namespace Ailot.Application;

/// <summary>The public analysis scenario: identify, confirm, run the research, read the state.</summary>
public interface ICompanyAnalysisService
{
    /// <summary>Identifies the company and stores a new session in the Identified state.</summary>
    /// <param name="input">Normalized visitor input.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The public session identifier.</returns>
    Task<Guid> IdentifyAsync(CompanyInput input, CancellationToken cancellationToken);

    /// <summary>Confirms one candidate and queues the research operation.</summary>
    /// <param name="id">Public session identifier.</param>
    /// <param name="candidateIndex">Index of the candidate in the stored list.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentOutOfRangeException">The candidate index is outside the stored list.</exception>
    /// <exception cref="InvalidOperationException">The session is not in the Identified state.</exception>
    Task ConfirmAsync(Guid id, int candidateIndex, CancellationToken cancellationToken);

    /// <summary>Queues a failed session again.</summary>
    /// <param name="id">Public session identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>false</c> when the session does not exist, expired, or is not in the Failed state.</returns>
    Task<bool> RetryAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Reads the session for the screens; <c>null</c> when it does not exist or expired.</summary>
    /// <param name="id">Public session identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<CompanyAnalysisView?> GetAsync(Guid id, CancellationToken cancellationToken);
}
