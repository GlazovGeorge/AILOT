using System.Globalization;

namespace Market.Domain;

/// <summary>
/// Разбор цены, введённой человеком в рублях («12,5», «12.50» — запятая и точка равнозначны),
/// в копейки для хранения (DATABASE.md — цена всегда <c>long</c> в копейках, никогда не
/// <c>decimal</c>/<c>double</c>).
/// </summary>
public static class RublesToKopecks
{
    /// <summary>Разбирает строку. Неудача — понятная причина, а не текст исключения.</summary>
    public static bool TryParse(string? input, out long kopecks, out string? error)
    {
        kopecks = 0;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "Цена не может быть пустой.";
            return false;
        }

        var normalized = input.Trim().Replace(',', '.');
        if (!decimal.TryParse(
                normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var rubles))
        {
            error = $"«{input}» не похоже на цену.";
            return false;
        }

        if (rubles < 0)
        {
            error = "Цена не может быть отрицательной.";
            return false;
        }

        kopecks = (long)Math.Round(rubles * 100m, MidpointRounding.AwayFromZero);
        error = null;
        return true;
    }
}
