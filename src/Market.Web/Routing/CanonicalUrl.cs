using Microsoft.AspNetCore.Http;

namespace Market.Web.Routing;

/// <summary>
/// Каноническая форма адреса публичной страницы витрины — нижний регистр, без хвостового
/// слэша. Список нормализуемых путей — первый сегмент публичных страниц из <c>docs/SEO.md</c>;
/// <c>/cabinet</c>, <c>/console</c>, <c>/account</c> и статика сюда не входят не потому, что
/// исключены явно, а потому что их первый сегмент не значится в списке.
/// </summary>
internal static class CanonicalUrl
{
    private static readonly HashSet<string> PublicFirstSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "catalog", "category", "product", "sellers", "seller", "search", "page", "sitemap.xml", "robots.txt",
    };

    /// <summary>
    /// <c>true</c> и каноническая форма в <paramref name="normalized"/>, если адрес относится
    /// к публичной странице и отличается от своей канонической формы; иначе <c>false</c>
    /// (в том числе для корня — у него нормализовать нечего).
    /// </summary>
    public static bool TryNormalize(PathString path, out PathString normalized)
    {
        normalized = default;
        var value = path.Value;
        if (string.IsNullOrEmpty(value) || value == "/")
        {
            return false;
        }

        var segments = value.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || !PublicFirstSegments.Contains(segments[0]))
        {
            return false;
        }

        var canonical = "/" + string.Join('/', segments.Select(s => s.ToLowerInvariant()));
        if (canonical == value)
        {
            return false;
        }

        normalized = canonical;
        return true;
    }
}
