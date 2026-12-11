using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Market.Web.TagHelpers;

/// <summary>
/// Каркас списка консоли: заголовок и главное действие справа, дальше —
/// произвольное содержимое (поиск, фильтры, таблица, пейджер, состояния).
/// </summary>
[HtmlTargetElement("list-shell")]
public sealed class ListShellTagHelper : TagHelper
{
    public required string Title { get; set; }

    public string? ActionText { get; set; }

    public string? ActionUrl { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "section";
        output.Attributes.SetAttribute("class", "list-shell");

        var child = await output.GetChildContentAsync();

        var action = string.IsNullOrEmpty(ActionUrl)
            ? string.Empty
            : $"<a class=\"btn-primary\" href=\"{System.Net.WebUtility.HtmlEncode(ActionUrl)}\">{System.Net.WebUtility.HtmlEncode(ActionText)}</a>";

        output.Content.SetHtmlContent(
            $"<header class=\"list-shell-header\"><h1>{System.Net.WebUtility.HtmlEncode(Title)}</h1>{action}</header>"
            + $"<div class=\"list-shell-body\">{child.GetContent()}</div>");
    }
}
