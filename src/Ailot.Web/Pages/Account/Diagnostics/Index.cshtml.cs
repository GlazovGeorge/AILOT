using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Account.Diagnostics;

/// <summary>
/// Старый адрес «Мои диагностики» перенаправляет заказчика к его сохранённым разборам.
/// </summary>
[Authorize]
public sealed class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.IsInRole(IdentityRoles.Buyer))
        {
            return RedirectPermanent("/cabinet/customer/analyst");
        }

        return User.IsInRole(IdentityRoles.Owner)
            ? RedirectPermanent("/console")
            : RedirectPermanent("/cabinet");
    }
}
