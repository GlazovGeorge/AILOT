namespace Ailot.Infrastructure.Search;

/// <summary>
/// Settings of the web search service, configuration section <c>Search</c>. The endpoint and the limits
/// are ordinary settings; the API key is a secret and lives in user-secrets in development and in an
/// environment variable on the server, never in the repository. Without a key the application registers
/// the honest "not configured" client.
/// </summary>
public sealed class SearchOptions
{
    /// <summary>
    /// Search provider: <c>brave</c> (API key required) or <c>bing</c> (keyless HTML endpoint used as a
    /// fallback until a commercial search key exists). A provider, not a constant: the scenario asks
    /// for open sources, and every installation may have its own way to get them.
    /// </summary>
    public string Provider { get; set; } = "brave";

    /// <summary>Search service endpoint of the Brave Search API.</summary>
    public string Endpoint { get; set; } = "https://api.search.brave.com/res/v1/web/search";

    /// <summary>HTML search endpoint of Bing used when <see cref="Provider"/> is <c>bing</c>.</summary>
    public string BingEndpoint { get; set; } = "https://www.bing.com/search";

    /// <summary>
    /// Company search endpoint of the open registry site 1cont used when <see cref="Provider"/> is
    /// <c>onecont</c>: it answers "who exactly is this company" for a name or tax number, which is the
    /// first stage of the analysis. A provider, not a constant.
    /// </summary>
    public string OneContEndpoint { get; set; } = "https://www.1cont.ru/contragent/search";

    /// <summary>API key; a secret, never logged and never committed.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Upper bound of results requestable in one call.</summary>
    public int MaxResults { get; set; } = 8;

    /// <summary>Time budget of one search call.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
