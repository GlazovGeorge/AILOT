using System.Globalization;
using System.Text.RegularExpressions;
using Market.Domain;

namespace Market.Web.Seo;

/// <summary>Итоговые <c>title</c>, <c>description</c> и <c>H1</c> страницы после наложения ручных полей на формулу.</summary>
public sealed record SeoSnippet(string Title, string Description, string H1);

/// <summary>
/// Формулы <c>title</c>/<c>description</c> страниц витрины — одно место и для самой витрины, и для
/// предпросмотра сниппета в кабинете и консоли, чтобы предпросмотр не мог разойтись со страницей.
/// Бренд в формулы не входит — его добавляет макет.
/// </summary>
public static partial class SeoFormulas
{
    public const int DescriptionLength = 160;

    /// <summary>Видимая поисковиком длина <c>title</c> без бренда — сверх неё предпросмотр предупреждает.</summary>
    public const int VisibleTitleLength = 60;

    public static string ProductTitle(string name, string sellerName) => $"{name} — {sellerName}";

    public static string ProductDescription(string name, string shortDescription, string sellerName, long priceKopecks)
    {
        var rubles = (priceKopecks / 100m).ToString("0.00", CultureInfo.InvariantCulture);
        var summary = string.IsNullOrWhiteSpace(shortDescription) ? name : shortDescription;
        return Truncate($"{summary} От продавца «{sellerName}». Цена {rubles} ₽.", DescriptionLength);
    }

    public static string CategoryTitle(string name, int sellerCount) =>
        sellerCount > 0 ? $"{name} — купить у {sellerCount} продавцов" : name;

    public static string CategoryDescription(string name, int sellerCount) =>
        $"{name}: товары от {sellerCount} продавцов на маркетплейсе. Цена и наличие — у каждого продавца свои.";

    /// <summary>Первые знаки содержимого без разметки, обрезка по границе слова.</summary>
    public static string PageDescription(string contentHtml)
    {
        var text = TagPattern().Replace(contentHtml, " ");
        text = WhitespacePattern().Replace(text, " ").Trim();
        return Truncate(text, DescriptionLength);
    }

    /// <summary>Заполненное ручное поле перекрывает формулу, пустое — оставляет её.</summary>
    public static SeoSnippet Resolve(SeoFields seo, string formulaTitle, string formulaDescription, string defaultH1) =>
        new(
            seo.Title.Length > 0 ? seo.Title : formulaTitle,
            seo.Description.Length > 0 ? seo.Description : formulaDescription,
            seo.H1.Length > 0 ? seo.H1 : defaultH1);

    public static string Truncate(string value, int maxLength)
    {
        if (value.Length <= maxLength)
        {
            return value;
        }

        var cut = value[..maxLength];
        var lastSpace = cut.LastIndexOf(' ');
        return (lastSpace > 0 ? cut[..lastSpace] : cut).TrimEnd() + "…";
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();
}
