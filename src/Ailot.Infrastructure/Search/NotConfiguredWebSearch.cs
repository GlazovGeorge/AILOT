using Ailot.Application;

namespace Ailot.Infrastructure.Search;

/// <summary>
/// Honest "not configured" search: the scenario sees <see cref="IsConfigured"/> and says that the search
/// is not configured instead of reporting "nothing found". A call returns an empty list, which is the
/// port's valid answer; the caller must check <see cref="IsConfigured"/> first to tell the two apart.
/// </summary>
internal sealed class NotConfiguredWebSearch : IWebSearch
{
    /// <inheritdoc />
    public bool IsConfigured => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<WebSearchResult>> SearchAsync(
        string query, int maxResults, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<WebSearchResult>>([]);
}
