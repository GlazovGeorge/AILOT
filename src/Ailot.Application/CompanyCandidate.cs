namespace Ailot.Application;

/// <summary>
/// One company candidate found for the visitor's input. Missing requisites stay <c>null</c>: the
/// scenario shows them as "not found" instead of inventing a value.
/// </summary>
/// <param name="DisplayName">Name shown to the visitor.</param>
/// <param name="SiteUrl">Website address, if found.</param>
/// <param name="Inn">Taxpayer identification number, if found.</param>
/// <param name="Ogrn">State registration number, if found.</param>
/// <param name="City">City, if found.</param>
/// <param name="Address">Address, if found.</param>
/// <param name="Activity">Line of business, if found.</param>
/// <param name="SourceUrls">Pages the candidate data came from.</param>
/// <param name="Confidence">How sure the identifier is, 0–100.</param>
public sealed record CompanyCandidate(
    string DisplayName,
    string? SiteUrl,
    string? Inn,
    string? Ogrn,
    string? City,
    string? Address,
    string? Activity,
    IReadOnlyList<string> SourceUrls,
    int Confidence);
