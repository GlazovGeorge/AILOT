using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Products;

/// <summary>
/// Прежний адрес раздела «Решения» переехал на <c>/console/solutions</c>. Параметры фильтра у
/// старого и нового списка называются одинаково, поэтому строка запроса переносится как есть;
/// ответ — постоянное перенаправление, чтобы внешние ссылки и закладки продолжали работать.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsView)]
public class IndexModel : PageModel
{
    public IActionResult OnGet() =>
        RedirectPermanent("/console/solutions" + (Request.QueryString.HasValue ? Request.QueryString.Value : string.Empty));
}
