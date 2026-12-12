namespace Ailot.Application;

/// <summary>Web search service behind a setting: the scenario never talks to a search engine directly.</summary>
public interface IWebSearch
{
    /// <summary>
    /// <c>false</c> when the service address or key is not configured. The scenario must then say
    /// "search is not configured" instead of "nothing found": these are different answers.
    /// </summary>
    bool IsConfigured { get; }

    /// <summary>Returns up to <paramref name="maxResults"/> results; an empty list is a valid answer.</summary>
    /// <param name="query">Search query assembled by the application.</param>
    /// <param name="maxResults">Upper bound of results.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<WebSearchResult>> SearchAsync(string query, int maxResults, CancellationToken cancellationToken);
}
