using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Account.Pilots;

/// <summary>
/// Старый адрес «Мои пилоты» показывал зашитые демо-строки — заменён постоянным переходом
/// в кабинет заказчика, где пилоты ищутся по настоящим данным.
/// </summary>
[Authorize]
public sealed class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.IsInRole(IdentityRoles.Buyer))
        {
            return RedirectPermanent("/cabinet/customer/pilots");
        }

        return User.IsInRole(IdentityRoles.Owner)
            ? RedirectPermanent("/console")
            : RedirectPermanent("/cabinet");
    }
}
