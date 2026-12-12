using System.Net;

namespace Ailot.Infrastructure.Web;

/// <summary>
/// Primary HTTP handler of the collector. Automatic redirects are disabled on purpose: the collector
/// follows redirects itself so every hop is checked against the address policy, the robots rules and
/// the redirect limit. With the default handler (automatic redirects on) those checks would be skipped
/// for the whole chain.
/// </summary>
internal static class PageCollectorHttpHandler
{
    /// <summary>Creates the handler registered as the primary handler of the collector's typed client.</summary>
    public static HttpMessageHandler Create() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
    };
}
