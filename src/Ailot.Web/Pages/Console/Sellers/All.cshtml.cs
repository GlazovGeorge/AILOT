using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Sellers;

/// <summary>
/// Прежний адрес списка исполнителей переехал в раздел «Разработчики». Параметры старого фильтра
/// переносятся в новые имена (<c>q</c> → <c>search</c>) — ссылка с фильтром продолжает показывать
/// то же самое; ответ — постоянное перенаправление.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersView)]
public class AllModel : PageModel
{
    public IActionResult OnGet()
    {
        var state = Request.Query["state"].ToString();
        var search = Request.Query["q"].ToString();

        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(state))
        {
            parts.Add("state=" + Uri.EscapeDataString(state));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            parts.Add("search=" + Uri.EscapeDataString(search));
        }

        var target = "/console/developers" + (parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts));
        return RedirectPermanent(target);
    }
}
