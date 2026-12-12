using System.Globalization;
using System.Text;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Grader of the sandbox tasks: compares the learner answer with the expected one. Numbers are compared
/// as numbers, text is compared without the case, the spaces and the percent signs, so «10%» and «10»
/// are the same answer for the counted share.
/// </summary>
public static class SandboxGrader
{
    /// <summary>True when the learner answer matches the expected answer.</summary>
    public static bool IsCorrect(string expected, string answer)
    {
        var normalizedExpected = Normalize(expected);
        var normalizedAnswer = Normalize(answer);
        if (normalizedExpected.Length == 0 || normalizedAnswer.Length == 0)
        {
            return false;
        }

        if (decimal.TryParse(normalizedExpected, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var expectedNumber)
            && decimal.TryParse(normalizedAnswer, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var answerNumber))
        {
            return expectedNumber == answerNumber;
        }

        return string.Equals(normalizedExpected, normalizedAnswer, StringComparison.Ordinal);
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (character is '%' or ' ' or '\u00a0')
            {
                continue;
            }

            builder.Append(character == ',' ? '.' : character);
        }

        return builder.ToString();
    }
}
