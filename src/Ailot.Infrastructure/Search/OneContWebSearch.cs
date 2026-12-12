using System.Net;
using System.Text.RegularExpressions;
using Ailot.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Search;

/// <summary>
/// Company search through the open registry site 1cont. The first stage of the analysis needs exactly
/// this: a list of legal entities whose name matches what the visitor typed, with a link to the full
/// card (INN, OGRN, address) that the visitor confirms. It is a search provider like any other — the
/// endpoint is a setting, and switching to a commercial search engine changes no scenario code.
/// </summary>
internal sealed partial class OneContWebSearch(
    HttpClient httpClient,
    IOptions<SearchOptions> options,
    ILogger<OneContWebSearch> logger) : IWebSearch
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

        var endpoint = options.Value.OneContEndpoint;
        var separator = endpoint.Contains('?') ? '&' : '?';
        var uri = new Uri($"{endpoint}{separator}q={Uri.EscapeDataString(query)}", UriKind.Absolute);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml");
        request.Headers.TryAddWithoutValidation("Accept-Language", "ru-RU,ru;q=0.9,en;q=0.8");

        try
        {
            using var response = await httpClient.SendAsync(request, budget.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Company search answered with status {StatusCode}.", (int)response.StatusCode);
                return [];
            }

            var html = await response.Content.ReadAsStringAsync(budget.Token);
            return ReadResults(html, count);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Company search did not answer within {TimeoutSeconds} seconds.", options.Value.TimeoutSeconds);
            return [];
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Company search is unreachable.");
            return [];
        }
    }

    private static IReadOnlyList<WebSearchResult> ReadResults(string html, int count)
    {
        var found = new List<WebSearchResult>(count);
        foreach (Match block in ResultBlock().Matches(html))
        {
            if (found.Count >= count)
            {
                break;
            }

            var href = WebUtility.HtmlDecode(block.Groups[1].Value);
            if (!href.StartsWith("/contragent/", StringComparison.Ordinal))
            {
                continue;
            }

            var titleMatch = TitleText().Match(block.Value);
            var title = titleMatch.Success ? CleanText(titleMatch.Groups[1].Value) : string.Empty;
            if (title.Length == 0)
            {
                continue;
            }

            var parts = new List<string>();
            foreach (Match part in TextPart().Matches(block.Value))
            {
                var value = CleanText(part.Groups[1].Value);
                if (value.Length > 0)
                {
                    parts.Add(value);
                }
            }

            var url = "https://www.1cont.ru" + href;
            found.Add(new WebSearchResult(url, title, string.Join("; ", parts)));
        }

        return found;
    }

    private static string CleanText(string html)
    {
        var text = Tags().Replace(html, " ");
        text = WebUtility.HtmlDecode(text);
        return Whitespace().Replace(text, " ").Trim();
    }

    [GeneratedRegex("<a class=\"search-result-item__wrapper\" href=\"([^\"]+)\">([\\s\\S]*?)</a>", RegexOptions.IgnoreCase)]
    private static partial Regex ResultBlock();

    [GeneratedRegex("<span class=\"search-result-item__wrapper__title__text\">([\\s\\S]*?)</span>", RegexOptions.IgnoreCase)]
    private static partial Regex TitleText();

    [GeneratedRegex("<div class=\"search-result-item__wrapper__text[^\"]*\">([\\s\\S]*?)</div>", RegexOptions.IgnoreCase)]
    private static partial Regex TextPart();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();

    [GeneratedRegex("\\s+")]
    private static partial Regex Whitespace();
}
