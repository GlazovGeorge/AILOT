using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Sellers;

/// <summary>
/// Прежний адрес блокировки исполнителя. Блокировка теперь действие карточки разработчика
/// (POST с причиной и письмом), поэтому GET старого адреса ведёт постоянным перенаправлением
/// в карточку, где стоит форма блокировки.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersBlock)]
public class BlockModel : PageModel
{
    public IActionResult OnGet(int id) => RedirectPermanent($"/console/developers/{id}");
}
