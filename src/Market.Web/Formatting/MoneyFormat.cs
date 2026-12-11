using System.Globalization;

namespace Market.Web.Formatting;

/// <summary>Перевод цены из копеек (хранение — DATABASE.md, «Цена») в рубли для показа.</summary>
public static class MoneyFormat
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ru-RU");

    /// <summary>Например, 105000 копеек → «1 050,00 ₽».</summary>
    public static string Rubles(long kopecks) =>
        (kopecks / 100m).ToString("N2", Culture) + " ₽";
}
