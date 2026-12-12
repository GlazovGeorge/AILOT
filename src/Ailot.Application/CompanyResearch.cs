namespace Ailot.Application;

/// <summary>Result of the research step: what the company does and the preliminary problems found.</summary>
/// <param name="Summary">Two to four sentences about the company, based on the collected sources.</param>
/// <param name="Activities">Lines of business found in the sources.</param>
/// <param name="Problems">Preliminary problems; never empty, an empty result is reported as an error.</param>
public sealed record CompanyResearch(
    string Summary,
    IReadOnlyList<string> Activities,
    IReadOnlyList<BusinessProblem> Problems);
