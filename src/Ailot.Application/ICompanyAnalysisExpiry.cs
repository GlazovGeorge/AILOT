namespace Ailot.Application;

/// <summary>
/// Deletes the analysis sessions whose retention period has expired, so the public scenario does not
/// keep data and rows forever. Called by the background worker when the queue is idle.
/// </summary>
public interface ICompanyAnalysisExpiry
{
    /// <summary>Deletes at most <paramref name="maxRows"/> expired sessions and returns how many were deleted.</summary>
    /// <param name="maxRows">Upper bound of one pass; a positive number keeps a sweep from locking the table for long.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxRows"/> is not positive.</exception>
    Task<int> DeleteExpiredAsync(int maxRows, CancellationToken cancellationToken);
}
