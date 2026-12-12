using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Account.Diagnostics;

/// <summary>
/// Старый адрес «Мои диагностики» показывал зашитые демо-строки — заменён постоянным переходом
/// в кабинет: у заказчика это обзор, где видны его заявки и пилоты.
/// </summary>
[Authorize]
public sealed class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.IsInRole(IdentityRoles.Buyer))
        {
            return RedirectPermanent("/cabinet/customer");
        }

        return User.IsInRole(IdentityRoles.Owner)
            ? RedirectPermanent("/console")
            : RedirectPermanent("/cabinet");
    }
}
