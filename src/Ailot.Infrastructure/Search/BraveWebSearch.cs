using System.Text.Json;
using Ailot.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Search;

/// <summary>
/// Brave Search client. The search service is a setting, so the scenario never talks to a search engine
/// directly. The query text is never logged: a company name is private enough not to leak into logs; the
/// log carries the status of a failed call only.
/// </summary>
internal sealed class BraveWebSearch(
    HttpClient httpClient,
    IOptions<SearchOptions> options,
    ILogger<BraveWebSearch> logger) : IWebSearch
{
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

        using var request = new HttpRequestMessage(HttpMethod.Get, BuildUri(query, count));
        request.Headers.TryAddWithoutValidation("X-Subscription-Token", options.Value.ApiKey);
        request.Headers.TryAddWithoutValidation("Accept", "application/json");

        try
        {
            using var response = await httpClient.SendAsync(request, budget.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Search service answered with status {StatusCode}.", (int)response.StatusCode);
                return [];
            }

            var body = await response.Content.ReadAsStringAsync(budget.Token);
            return ReadResults(body, count);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Search service did not answer within {TimeoutSeconds} seconds.", options.Value.TimeoutSeconds);
            return [];
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Search service is unreachable.");
            return [];
        }
    }

    private Uri BuildUri(string query, int count)
    {
        var endpoint = options.Value.Endpoint;
        var separator = endpoint.Contains('?') ? '&' : '?';
        return new Uri(
            $"{endpoint}{separator}q={Uri.EscapeDataString(query)}&count={count}",
            UriKind.Absolute);
    }

    private IReadOnlyList<WebSearchResult> ReadResults(string body, int count)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Search service returned an unreadable answer.");
            return [];
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty("web", out var web) ||
                !web.TryGetProperty("results", out var results) ||
                results.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            var found = new List<WebSearchResult>(count);
            foreach (var item in results.EnumerateArray())
            {
                if (found.Count >= count)
                {
                    break;
                }

                var url = item.TryGetProperty("url", out var urlElement) ? urlElement.GetString() : null;
                if (url is null || !IsHttpUrl(url))
                {
                    continue;
                }

                var title = item.TryGetProperty("title", out var titleElement)
                    ? titleElement.GetString() ?? string.Empty
                    : string.Empty;
                var description = item.TryGetProperty("description", out var descriptionElement)
                    ? descriptionElement.GetString() ?? string.Empty
                    : string.Empty;

                found.Add(new WebSearchResult(url, title, description));
            }

            return found;
        }
    }

    private static bool IsHttpUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
