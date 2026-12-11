using HtmlAgilityPack;

namespace Market.Infrastructure.Catalog;

/// <summary>
/// Очистка HTML-описаний перед записью в БД — чужой HTML не попадает как есть. Общая для импорта
/// каталога и правки описания товара продавцом в кабинете — источник недоверенный в обоих случаях.
/// Список тегов и атрибутов зеркалит проверенный на живом каталоге v1 (tools/import.php).
/// </summary>
public static class HtmlSanitizer
{
    private static readonly HashSet<string> AllowedTags =
        [
            "p", "br", "b", "strong", "i", "em", "ul", "ol", "li", "table", "thead", "tbody", "tr", "td", "th",
            "h2", "h3", "h4", "a",
            "details", "summary",
        ];

    private static readonly HashSet<string> AllowedAttributes = ["colspan", "rowspan"];

    private static readonly HashSet<string> RemoveEntirelyTags = ["script", "style", "iframe", "object", "embed", "noscript"];

    /// <summary>Возвращает очищенный HTML: разрешённые теги остаются, прочие разворачиваются в текст.</summary>
    public static string Sanitize(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        SanitizeChildren(doc.DocumentNode);

        return doc.DocumentNode.InnerHtml.Trim();
    }

    private static void SanitizeChildren(HtmlNode parent)
    {
        foreach (var node in parent.ChildNodes.ToList())
        {
            if (node.NodeType is HtmlNodeType.Text or HtmlNodeType.Comment)
            {
                if (node.NodeType is HtmlNodeType.Comment)
                {
                    node.Remove();
                }

                continue;
            }

            var tag = node.Name.ToLowerInvariant();
            if (RemoveEntirelyTags.Contains(tag))
            {
                node.Remove();
                continue;
            }

            SanitizeChildren(node);

            if (!AllowedTags.Contains(tag))
            {
                foreach (var child in node.ChildNodes.ToList())
                {
                    parent.InsertBefore(child, node);
                }

                node.Remove();
                continue;
            }

            foreach (var attribute in node.Attributes.ToList())
            {
                var attributeName = attribute.Name.ToLowerInvariant();

                // href — не в AllowedAttributes: имя одно и то же на любом теге, а допустимо
                // только на <a>, и только со схемой http/https (иначе javascript: и т.п.
                // проходили бы как обычная строка — обычная проверка имени этого не ловит).
                if (tag == "a" && attributeName == "href")
                {
                    if (!IsHttpUrl(attribute.Value) && !IsSiteRelative(attribute.Value))
                    {
                        node.Attributes.Remove(attribute);
                    }

                    continue;
                }

                if (!AllowedAttributes.Contains(attributeName))
                {
                    node.Attributes.Remove(attribute);
                }
            }
        }
    }

    /// <summary>Ссылка внутрь площадки: один ведущий «/» (не «//», это чужой хост без схемы).</summary>
    private static bool IsSiteRelative(string? value) =>
        value is { Length: > 0 } && value[0] == '/' && !(value.Length > 1 && value[1] == '/');

    private static bool IsHttpUrl(string? value) =>
        !string.IsNullOrEmpty(value) && Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
