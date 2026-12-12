using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Account;

[AllowAnonymous]
public class LogoutModel(SignInManager<ApplicationUser> signInManager) : PageModel
{
    /// <summary>
    /// Выход по ссылке из шапки витрины. Страницы витрины кешируются, поэтому форма с
    /// antiforgery-маркером там не годится: в закешированной разметке маркер оказался бы
    /// чужим. Ссылка завершает сессию только у того, кто по ней перешёл; POST тоже работает.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        await signInManager.SignOutAsync();
        return LocalRedirect("/");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        return LocalRedirect("/");
    }
}
