using System.Net;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Market.Web.TagHelpers;

/// <summary>Одна вкладка карточки консоли — ключ в <c>?tab=</c> и подпись.</summary>
public sealed record CardTab(string Key, string Label);

/// <summary>
/// Каркас карточки консоли: вкладки (активная — в URL через <c>?tab=</c>),
/// произвольное содержимое (поля формы — забота страницы), фиксированная нижняя панель
/// «Сохранить» / «Сохранить и закрыть», отдельно — блок удаления со ссылкой на подтверждение.
/// Ожидается внутри <c>&lt;form method="post"&gt;</c> страницы — сами кнопки ничего не отправляют.
/// </summary>
[HtmlTargetElement("card-shell")]
public sealed class CardShellTagHelper : TagHelper
{
    public IReadOnlyList<CardTab>? Tabs { get; set; }

    public string? ActiveTab { get; set; }

    /// <summary>Строит адрес текущей карточки с указанной вкладкой (тот же путь, другой <c>?tab=</c>).</summary>
    public Func<string, string>? BuildTabUrl { get; set; }

    /// <summary>Адрес страницы подтверждения удаления. Пусто — блок удаления не показывается (новая карточка).</summary>
    public string? DeleteUrl { get; set; }

    public string DeleteLabel { get; set; } = "Удалить";

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.Attributes.SetAttribute("class", "card-shell");

        var body = await output.GetChildContentAsync();

        var tabsHtml = string.Empty;
        if (Tabs is { Count: > 0 } && BuildTabUrl is not null)
        {
            var tabLinks = string.Concat(Tabs.Select(tab =>
            {
                var isActive = tab.Key == ActiveTab;
                var cls = isActive ? " class=\"active\" aria-current=\"page\"" : string.Empty;
                return $"<a href=\"{WebUtility.HtmlEncode(BuildTabUrl(tab.Key))}\"{cls}>{WebUtility.HtmlEncode(tab.Label)}</a>";
            }));
            tabsHtml = $"<nav class=\"card-tabs\">{tabLinks}</nav>";
        }

        var deleteHtml = string.IsNullOrEmpty(DeleteUrl)
            ? string.Empty
            : $"<div class=\"card-delete-block\"><a href=\"{WebUtility.HtmlEncode(DeleteUrl)}\">{WebUtility.HtmlEncode(DeleteLabel)}</a></div>";

        output.Content.SetHtmlContent(
            tabsHtml
            + $"<div class=\"card-body\">{body.GetContent()}</div>"
            + deleteHtml
            + "<div class=\"card-actions\">"
            + "<button type=\"submit\" name=\"action\" value=\"save\">Сохранить</button>"
            + "<button type=\"submit\" name=\"action\" value=\"save-close\">Сохранить и закрыть</button>"
            + "</div>");
    }
}
