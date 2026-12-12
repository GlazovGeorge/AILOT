using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Ailot.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Search;

/// <summary>
/// Keyless web search through Bing's HTML endpoint. It exists because the first stage of the analysis
/// (who exactly is this company?) must work before a commercial search key is bought; the provider is a
/// setting, so switching to the Brave API changes no scenario code. The query is never logged.
/// </summary>
internal sealed partial class BingWebSearch(
    HttpClient httpClient,
    IOptions<SearchOptions> options,
    ILogger<BingWebSearch> logger) : IWebSearch
{
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    /// <inheritdoc />
    public bool IsConfigured => true;

    /// <inheritdoc />
    public async Task<IReadOnlyList<WebSearchResult>> SearchAsync(
        string query, int maxResults, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxResults, 1);

        var count = Math.Min(maxResults, options.Value.MaxResults);
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        var endpoint = options.Value.BingEndpoint;
        var separator = endpoint.Contains('?') ? '&' : '?';
        var uri = new Uri(
            $"{endpoint}{separator}q={Uri.EscapeDataString(query)}&count={count}&setlang=ru",
            UriKind.Absolute);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml");
        request.Headers.TryAddWithoutValidation("Accept-Language", "ru-RU,ru;q=0.9,en;q=0.8");

        try
        {
            using var response = await httpClient.SendAsync(request, budget.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Search provider answered with status {StatusCode}.", (int)response.StatusCode);
                return [];
            }

            var html = await response.Content.ReadAsStringAsync(budget.Token);
            return ReadResults(html, count);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Search provider did not answer within {TimeoutSeconds} seconds.", options.Value.TimeoutSeconds);
            return [];
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Search provider is unreachable.");
            return [];
        }
    }

    private IReadOnlyList<WebSearchResult> ReadResults(string html, int count)
    {
        var found = new List<WebSearchResult>(count);
        foreach (Match block in ResultBlock().Matches(html))
        {
            if (found.Count >= count)
            {
                break;
            }

            var titleMatch = TitleLink().Match(block.Value);
            if (!titleMatch.Success)
            {
                continue;
            }

            var url = DecodeTargetUrl(titleMatch.Groups[1].Value);
            if (url is null)
            {
                continue;
            }

            var title = CleanText(titleMatch.Groups[2].Value);
            if (title.Length == 0 || !IsHttpUrl(url))
            {
                continue;
            }

            var snippetMatch = Snippet().Match(block.Value);
            var snippet = snippetMatch.Success ? CleanText(snippetMatch.Groups[1].Value) : string.Empty;
            found.Add(new WebSearchResult(url, title, snippet));
        }

        return found;
    }

    /// <summary>
    /// Bing wraps the real address into <c>/ck/a?...&amp;u=a1&lt;base64url&gt;</c>; a direct link is kept as is.
    /// </summary>
    private static string? DecodeTargetUrl(string href)
    {
        var decoded = WebUtility.HtmlDecode(href);
        if (!Uri.TryCreate(decoded, UriKind.Absolute, out var uri))
        {
            return null;
        }

        if (!uri.Host.EndsWith("bing.com", StringComparison.OrdinalIgnoreCase) ||
            !uri.AbsolutePath.StartsWith("/ck/a", StringComparison.OrdinalIgnoreCase))
        {
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps ? decoded : null;
        }

        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var index = pair.IndexOf('=');
            if (index <= 0 || !pair[..index].Equals("u", StringComparison.Ordinal))
            {
                continue;
            }

            var value = Uri.UnescapeDataString(pair[(index + 1)..]);
            if (value.StartsWith("a1", StringComparison.Ordinal))
            {
                value = value[2..];
            }

            var base64 = value.Replace('-', '+').Replace('_', '/');
            base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
            try
            {
                var url = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                return IsHttpUrl(url) ? url : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        return null;
    }

    private static string CleanText(string html)
    {
        var text = Tags().Replace(html, " ");
        text = WebUtility.HtmlDecode(text);
        return Whitespace().Replace(text, " ").Trim();
    }

    private static bool IsHttpUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    [GeneratedRegex("<li\\s+class=\"b_algo\"[\\s\\S]*?</li>", RegexOptions.IgnoreCase)]
    private static partial Regex ResultBlock();

    [GeneratedRegex("<h2>\\s*<a[^>]*href=\"([^\"]+)\"[^>]*>([\\s\\S]*?)</a>", RegexOptions.IgnoreCase)]
    private static partial Regex TitleLink();

    [GeneratedRegex("<p[^>]*class=\"[^\"]*b_lineclamp[^\"]*\"[^>]*>([\\s\\S]*?)</p>", RegexOptions.IgnoreCase)]
    private static partial Regex Snippet();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex("\\s+")]
    private static partial Regex Whitespace();
}
