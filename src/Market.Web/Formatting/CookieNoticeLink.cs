namespace Market.Web.Formatting;

/// <summary>
/// Адрес ссылки плашки о куках. Его вводит владелец в настройках и выводит общий шаблон витрины,
/// поэтому наружу уходит только то, что точно ведёт по сайту или по обычному http(s)-адресу:
/// <c>javascript:</c>, <c>data:</c>, адрес без схемы и «//хост» отбрасываются.
/// </summary>
public static class CookieNoticeLink
{
    /// <summary>Безопасный адрес для <c>href</c> или <c>null</c> — ссылки не будет.</summary>
    public static string? SafeHref(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        var value = address.Trim();
        if (value.Any(char.IsWhiteSpace) || value.Contains('\\'))
        {
            return null;
        }

        // Путь сайта: «/page/politika». «//host/…» — это уже чужой адрес без схемы.
        if (value[0] == '/')
        {
            return value.Length > 1 && value[1] == '/' ? null : value;
        }

        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? value
            : null;
    }
}
