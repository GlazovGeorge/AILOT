namespace Ailot.Domain;

/// <summary>
/// Recognizes what the visitor typed: a website, a company name or a taxpayer number. Domain-level
/// normalization only: the parser does not check that a site exists and does not know about the network.
/// </summary>
public static class CompanyInputParser
{
    /// <summary>
    /// Longest accepted input. Mirrors the storage column and the visible field limit; a longer input is
    /// truncated by the screen, not by the parser, so changing this value is a contract change.
    /// </summary>
    public const int MaxInputLength = 500;

    /// <summary>Parses the raw visitor input into a normalized <see cref="CompanyInput"/>.</summary>
    /// <param name="raw">What the visitor typed; surrounding whitespace is ignored.</param>
    /// <returns>The normalized input with the recognized kind.</returns>
    /// <exception cref="ArgumentException">
    /// The input is null, empty, whitespace only, or longer than <see cref="MaxInputLength"/>.
    /// </exception>
    public static CompanyInput Parse(string? raw)
    {
        if (raw is null)
        {
            throw new ArgumentException("Input cannot be null.", nameof(raw));
        }

        var trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("Input cannot be empty.", nameof(raw));
        }

        if (trimmed.Length > MaxInputLength)
        {
            throw new ArgumentException(
                $"Input cannot be longer than {MaxInputLength} characters.", nameof(raw));
        }

        // A taxpayer number may be typed with spaces or hyphens between digit groups; the stored text is
        // the digits only. Ten digits is an organization, twelve is an individual entrepreneur.
        var digits = trimmed.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
        if (IsTaxpayerNumber(digits))
        {
            return new CompanyInput(digits, CompanyInputKind.Inn);
        }

        // A web address never contains whitespace. A bare domain is recognized by the dot; an explicit
        // scheme is trusted as typed. A single dot or dots only are not a site.
        if (LooksLikeSite(trimmed))
        {
            return new CompanyInput(trimmed, CompanyInputKind.Site);
        }

        return new CompanyInput(trimmed, CompanyInputKind.Name);
    }

    private static bool IsTaxpayerNumber(string digits) =>
        digits.Length is 10 or 12 && digits.All(char.IsAsciiDigit);

    private static bool LooksLikeSite(string text)
    {
        if (text.Any(char.IsWhiteSpace))
        {
            return false;
        }

        if (text.Contains("://", StringComparison.Ordinal))
        {
            return true;
        }

        return text.Contains('.', StringComparison.Ordinal) && text.Trim('.').Length > 0;
    }
}
