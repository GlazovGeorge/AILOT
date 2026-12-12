using Ailot.Domain;

namespace Ailot.Application;

/// <summary>Turns collected open sources into the company description and the preliminary problems.</summary>
public interface ICompanyResearcher
{
    /// <summary>Researches the confirmed company using only the supplied sources.</summary>
    /// <param name="company">The company confirmed by the visitor.</param>
    /// <param name="pages">Collected pages with plain text.</param>
    /// <param name="snippets">Search results used as additional data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="InvalidOperationException">
    /// The model answer could not be parsed, or no problem could be supported by the collected sources.
    /// </exception>
    Task<CompanyResearch> ResearchAsync(
        ConfirmedCompany company,
        IReadOnlyList<CollectedPage> pages,
        IReadOnlyList<WebSearchResult> snippets,
        CancellationToken cancellationToken);
}
