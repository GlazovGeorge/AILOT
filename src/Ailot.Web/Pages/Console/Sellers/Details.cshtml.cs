using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Sellers;

/// <summary>
/// Прежний адрес карточки исполнителя переехал в раздел «Разработчики»; ответ — постоянное
/// перенаправление на новую карточку, чтобы закладки на конкретного разработчика работали.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersView)]
public class DetailsModel : PageModel
{
    public IActionResult OnGet(int id) => RedirectPermanent($"/console/developers/{id}");
}
