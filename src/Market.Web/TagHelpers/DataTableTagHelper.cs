using System.Net;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Market.Web.TagHelpers;

/// <summary>
/// Каркас таблицы консоли: заголовок со ссылками сортировки через GET
/// (<c>?sort=</c>/<c>?dir=</c>), тело — произвольное содержимое (строки — забота страницы).
/// </summary>
[HtmlTargetElement("data-table")]
public sealed class DataTableTagHelper : TagHelper
{
    public required IReadOnlyList<TableColumn> Columns { get; set; }

    public string? SortKey { get; set; }

    public string SortDirection { get; set; } = "asc";

    /// <summary>Строит адрес той же страницы списка с заданным ключом и направлением сортировки.</summary>
    public required Func<string, string, string> BuildSortUrl { get; set; }

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "table";
        output.Attributes.SetAttribute("class", "data-table");

        var body = await output.GetChildContentAsync();

        var headerCells = string.Concat(Columns.Select(column =>
        {
            if (column.SortKey is null)
            {
                return $"<th>{WebUtility.HtmlEncode(column.Header)}</th>";
            }

            var isActive = column.SortKey == SortKey;
            var nextDirection = isActive && SortDirection == "asc" ? "desc" : "asc";
            var indicator = isActive ? (SortDirection == "asc" ? " ▲" : " ▼") : string.Empty;
            var url = BuildSortUrl(column.SortKey, nextDirection);
            return $"<th><a href=\"{WebUtility.HtmlEncode(url)}\">{WebUtility.HtmlEncode(column.Header)}{indicator}</a></th>";
        }));

        output.Content.SetHtmlContent($"<thead><tr>{headerCells}</tr></thead><tbody>{body.GetContent()}</tbody>");
    }
}
