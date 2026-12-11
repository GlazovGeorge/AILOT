using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Ailot.Application;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Web;

/// <summary>
/// Loads a foreign page and converts it to plain text. Every address is checked before it is requested:
/// only http/https on standard ports, and only public addresses (no loopback, private, link-local,
/// multicast or unique-local ranges). Redirects are followed by the collector itself so every hop is
/// checked again. The page text never reaches the log; only the reason of a refusal does.
/// </summary>
internal sealed partial class HttpPageCollector(
    HttpClient httpClient,
    IOptions<PageCollectorOptions> options,
    RobotsPolicyCache robotsCache,
    IHostAddressResolver addressResolver,
    ILogger<HttpPageCollector> logger) : IPageCollector
{
    /// <inheritdoc />
    public async Task<CollectedPage?> FetchAsync(Uri url, CancellationToken cancellationToken)
    {
        if (!IsSupportedUrl(url))
        {
            logger.LogWarning("Page fetch refused: unsupported address {Scheme} or port.", url.Scheme);
            return null;
        }

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        try
        {
            var pageUri = url;

            for (var redirect = 0; redirect <= options.Value.MaxRedirects; redirect++)
            {
                if (!await IsPublicHostAsync(pageUri, budget.Token))
                {
                    logger.LogWarning("Page fetch refused: the address resolves to a non-public host.");
                    return null;
                }

                if (!await IsAllowedByRobotsAsync(pageUri, budget.Token))
                {
                    logger.LogWarning("Page fetch refused: robots.txt disallows the page.");
                    return null;
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, pageUri);
                request.Headers.UserAgent.ParseAdd(options.Value.UserAgent);

                using var response = await httpClient.SendAsync(
                    request, HttpCompletionOption.ResponseHeadersRead, budget.Token);

                if (IsRedirect(response.StatusCode))
                {
                    var location = response.Headers.Location;
                    if (location is null)
                    {
                        logger.LogWarning("Page fetch refused: redirect without a location.");
                        return null;
                    }

                    pageUri = location.IsAbsoluteUri ? location : new Uri(pageUri, location);
                    if (!IsSupportedUrl(pageUri))
                    {
                        logger.LogWarning("Page fetch refused: redirect to an unsupported address.");
                        return null;
                    }

                    continue;
                }

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    logger.LogWarning("Page fetch failed: the site answered {StatusCode}.", (int)response.StatusCode);
                    return null;
                }

                if (!IsAllowedContentType(response.Content.Headers.ContentType?.MediaType))
                {
                    logger.LogWarning("Page fetch refused: content type is not a page.");
                    return null;
                }

                var html = await ReadBoundedAsync(response.Content, budget.Token);
                if (html is null)
                {
                    logger.LogWarning("Page fetch refused: the page is larger than the limit.");
                    return null;
                }

                return ExtractPage(pageUri, html);
            }

            logger.LogWarning("Page fetch refused: more than {MaxRedirects} redirects.", options.Value.MaxRedirects);
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Page fetch refused: the time budget is over.");
            return null;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Page fetch failed: the site is unreachable.");
            return null;
        }
    }

    private static bool IsSupportedUrl(Uri url) =>
        url.IsAbsoluteUri
        && (url.Scheme == Uri.UriSchemeHttp || url.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrWhiteSpace(url.Host)
        && (url.IsDefaultPort || url.Port is 80 or 443);

    private static bool IsRedirect(HttpStatusCode statusCode) => (int)statusCode is >= 300 and <= 399;

    private async Task<bool> IsPublicHostAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (IPAddress.TryParse(uri.DnsSafeHost, out var literal))
        {
            return IsPublicAddress(literal);
        }

        try
        {
            var addresses = await addressResolver.ResolveAsync(uri.DnsSafeHost, cancellationToken);
            return addresses.Length > 0 && addresses.All(IsPublicAddress);
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address))
        {
            return false;
        }

        if (address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) ||
            address.Equals(IPAddress.Broadcast))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] is not (0 or 10 or 127)
                && !(bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                && !(bytes[0] == 192 && bytes[1] == 168)
                && !(bytes[0] == 169 && bytes[1] == 254)
                && !(bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127)
                && bytes[0] < 224;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal || address.IsIPv6Multicast || address.IsIPv6SiteLocal)
            {
                return false;
            }

            var bytes = address.GetAddressBytes();
            return (bytes[0] & 0xFE) != 0xFC;
        }

        return false;
    }

    private async Task<bool> IsAllowedByRobotsAsync(Uri target, CancellationToken cancellationToken)
    {
        var hostKey = $"{target.Scheme}://{target.Authority}";
        var rules = robotsCache.TryGet(hostKey);
        if (rules is null)
        {
            rules = await LoadRobotsAsync(target, cancellationToken);
            robotsCache.Set(hostKey, rules, TimeSpan.FromMinutes(options.Value.RobotsCacheMinutes));
        }

        return rules.Allows(target.AbsolutePath);
    }

    private async Task<RobotsRules> LoadRobotsAsync(Uri target, CancellationToken cancellationToken)
    {
        var robotsUri = new Uri($"{target.Scheme}://{target.Authority}/robots.txt");

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, robotsUri);
            request.Headers.UserAgent.ParseAdd(options.Value.UserAgent);
            using var response = await httpClient.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (response.StatusCode != HttpStatusCode.OK)
            {
                return RobotsRules.AllowAll;
            }

            var content = await ReadBoundedAsync(response.Content, cancellationToken);
            return content is null
                ? RobotsRules.AllowAll
                : RobotsRules.Parse(content, options.Value.UserAgent);
        }
        catch (HttpRequestException)
        {
            // An unreadable robots.txt does not block the page: the standard reading is "allowed".
            logger.LogInformation("robots.txt is unavailable; the host is treated as open.");
            return RobotsRules.AllowAll;
        }
    }

    private bool IsAllowedContentType(string? mediaType)
    {
        if (mediaType is null)
        {
            return false;
        }

        return options.Value.AllowedContentTypes
            .Any(allowed => string.Equals(allowed, mediaType, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<string?> ReadBoundedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        var limit = options.Value.MaxPageBytes;
        if (content.Headers.ContentLength is > 0 and var length && length > limit)
        {
            return null;
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;

        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > limit)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return System.Text.Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static CollectedPage ExtractPage(Uri uri, string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var title = Collapse(HtmlEntity.DeEntitize(
            document.DocumentNode.SelectSingleNode("//title")?.InnerText ?? string.Empty));

        var removable = document.DocumentNode.SelectNodes("//script|//style|//noscript|//iframe|//svg");
        if (removable is not null)
        {
            foreach (var node in removable)
            {
                node.Remove();
            }
        }

        var text = Collapse(HtmlEntity.DeEntitize(document.DocumentNode.InnerText));
        return new CollectedPage(uri.ToString(), title.Length > 0 ? title : uri.Host, text);
    }

    private static string Collapse(string value) =>
        Whitespace().Replace(value, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
