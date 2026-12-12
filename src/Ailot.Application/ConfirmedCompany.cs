namespace Ailot.Application;

/// <summary>
/// The company the visitor confirmed. This is the input of the research step; the same fields as
/// <see cref="CompanyCandidate"/>, without the confidence, because the visitor has confirmed it.
/// </summary>
/// <param name="DisplayName">Name confirmed by the visitor.</param>
/// <param name="SiteUrl">Website address, if known.</param>
/// <param name="Inn">Taxpayer identification number, if known.</param>
/// <param name="Ogrn">State registration number, if known.</param>
/// <param name="City">City, if known.</param>
/// <param name="Address">Address, if known.</param>
/// <param name="Activity">Line of business, if known.</param>
/// <param name="SourceUrls">Pages the data came from.</param>
public sealed record ConfirmedCompany(
    string DisplayName,
    string? SiteUrl,
    string? Inn,
    string? Ogrn,
    string? City,
    string? Address,
    string? Activity,
    IReadOnlyList<string> SourceUrls);
