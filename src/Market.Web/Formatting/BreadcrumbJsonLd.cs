using System.Text.Json.Nodes;

namespace Market.Web.Formatting;

/// <summary>Строит JSON-LD <c>BreadcrumbList</c> для категории и карточки товара (docs/SEO.md).</summary>
public static class BreadcrumbJsonLd
{
    /// <summary>
    /// <paramref name="crumbs"/> — от корня к текущей странице; последний элемент обычно без
    /// адреса (сам себя ссылкой не несёт — это же страница).
    /// </summary>
    public static string Build(HttpContext httpContext, params (string Name, string? Path)[] crumbs)
    {
        var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
        var items = new JsonArray();
        for (var i = 0; i < crumbs.Length; i++)
        {
            var (name, path) = crumbs[i];
            var item = new JsonObject
            {
                ["@type"] = "ListItem",
                ["position"] = i + 1,
                ["name"] = name,
            };
            if (path is not null)
            {
                item["item"] = baseUrl + path;
            }

            items.Add(item);
        }

        var document = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = items,
        };

        return document.ToJsonString();
    }
}
