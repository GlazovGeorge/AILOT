namespace Ailot.Application;

/// <summary>One web search result: the page address, its title and a snippet from the search service.</summary>
/// <param name="Url">Page address; only http and https are accepted by the search client.</param>
/// <param name="Title">Page title as the search service returned it.</param>
/// <param name="Snippet">Text fragment from the search service, used as data for the model.</param>
public sealed record WebSearchResult(string Url, string Title, string Snippet);
