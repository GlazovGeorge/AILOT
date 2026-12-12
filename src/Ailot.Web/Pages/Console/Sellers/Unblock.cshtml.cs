using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Sellers;

/// <summary>
/// Прежний адрес разблокировки исполнителя: разблокировка теперь действие карточки разработчика,
/// старый GET отвечает постоянным перенаправлением в карточку.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersBlock)]
public class UnblockModel : PageModel
{
    public IActionResult OnGet(int id) => RedirectPermanent($"/console/developers/{id}");
}
