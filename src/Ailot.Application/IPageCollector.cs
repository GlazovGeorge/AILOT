namespace Ailot.Application;

/// <summary>
/// The only place that loads a foreign page. Implementations must reject private and loopback addresses,
/// bound the size and time, follow redirects themselves and respect robots.txt.
/// </summary>
public interface IPageCollector
{
    /// <summary>Loads and converts one page to plain text; <c>null</c> when the load was refused or failed.</summary>
    /// <param name="url">Page address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<CollectedPage?> FetchAsync(Uri url, CancellationToken cancellationToken);
}
