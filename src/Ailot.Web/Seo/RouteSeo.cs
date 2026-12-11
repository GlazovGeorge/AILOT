using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace Ailot.Web.Seo;

/// <summary>
/// Служебные страницы витрины (главная, каталог, поиск, продавцы) — заголовки по умолчанию и
/// наложение ручных полей «SEO площадки» на <c>ViewData</c> страницы.
/// </summary>
public static class RouteSeo
{
    private static readonly Dictionary<string, (string Title, string H1)> Defaults = new()
    {
        ["/"] = ("Главная", "Маркетплейс ИИзящных программных решений"),
        ["/catalog"] = ("Каталог", "Каталог"),
        ["/search"] = ("Поиск", "Поиск"),
        ["/sellers"] = ("Продавцы", "Продавцы"),
        ["/manufacturers"] = ("Производители", "Производители"),
    };

    public static string DefaultTitle(string route) => Defaults[route].Title;

    public static string DefaultH1(string route) => Defaults[route].H1;

    /// <summary>
    /// Кладёт итоговый <c>title</c> в <c>ViewData["Title"]</c>, <c>description</c> — только если он
    /// переопределён (иначе остаётся формула страницы), и возвращает итоговый <c>H1</c>.
    /// </summary>
    public static async Task<string> ApplyAsync(
        ViewDataDictionary viewData, ISeoRouteQueries queries, string route, CancellationToken cancellationToken)
    {
        var seo = await queries.GetAsync(route, cancellationToken);
        var (title, h1) = Defaults[route];
        var snippet = SeoFormulas.Resolve(seo, title, string.Empty, h1);
        viewData["Title"] = snippet.Title;
        if (seo.Description.Length > 0)
        {
            viewData["Description"] = seo.Description;
        }

        return snippet.H1;
    }
}
