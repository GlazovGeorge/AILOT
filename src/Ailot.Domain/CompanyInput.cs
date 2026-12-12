namespace Ailot.Domain;

/// <summary>Normalized visitor input for the analysis scenario.</summary>
/// <param name="Text">
/// Trimmed text: a web address or domain, a company name, or a taxpayer number with separators removed.
/// </param>
/// <param name="Kind">How the text was recognized by <see cref="CompanyInputParser"/>.</param>
public sealed record CompanyInput(string Text, CompanyInputKind Kind);
