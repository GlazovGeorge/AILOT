using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Products;

/// <summary>
/// Прежний адрес паспорта решения переехал на <c>/console/solutions/{id}</c>; ответ — постоянное
/// перенаправление, чтобы ссылки из журнала действий и закладки продолжали работать.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsView)]
public class DetailsModel : PageModel
{
    public IActionResult OnGet(int id) => RedirectPermanent($"/console/solutions/{id}");
}
