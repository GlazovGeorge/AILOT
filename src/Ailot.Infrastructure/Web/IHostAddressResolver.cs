using System.Net;

namespace Ailot.Infrastructure.Web;

/// <summary>
/// Resolves a host name to its addresses. Separate from the collector so the address policy is testable
/// without real DNS, and so a different resolver (a local cache, a pinned list) can replace it.
/// </summary>
internal interface IHostAddressResolver
{
    /// <summary>Returns the addresses of the host; a failure is reported as an exception.</summary>
    /// <param name="host">Host name without a scheme.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken);
}

/// <summary>Default resolver backed by the system DNS.</summary>
internal sealed class DnsHostAddressResolver : IHostAddressResolver
{
    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken) =>
        Dns.GetHostAddressesAsync(host, cancellationToken);
}
