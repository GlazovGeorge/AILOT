namespace Ailot.Infrastructure.Search;

/// <summary>
/// Settings of the web search service, configuration section <c>Search</c>. The endpoint and the limits
/// are ordinary settings; the API key is a secret and lives in user-secrets in development and in an
/// environment variable on the server, never in the repository. Without a key the application registers
/// the honest "not configured" client.
/// </summary>
public sealed class SearchOptions
{
    /// <summary>Search service endpoint of the Brave Search API.</summary>
    public string Endpoint { get; set; } = "https://api.search.brave.com/res/v1/web/search";

    /// <summary>API key; a secret, never logged and never committed.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Upper bound of results requestable in one call.</summary>
    public int MaxResults { get; set; } = 8;

    /// <summary>Time budget of one search call.</summary>
    public int TimeoutSeconds { get; set; } = 10;
}
