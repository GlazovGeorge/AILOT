using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Sellers;

/// <summary>
/// Прежний адрес «Заявки исполнителей». Заявки больше не отдельный экран: они приходят фильтром
/// состояния в разделе «Разработчики», поэтому старый адрес отвечает постоянным перенаправлением —
/// внешние ссылки и закладки продолжают работать.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersView)]
public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectPermanent("/console/developers?state=Pending");
}
