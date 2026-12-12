using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Ailot.Application;
using Ailot.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Account;

/// <summary>
/// Профиль покупателя. Продавец и владелец сюда не привязаны — их роль отправляет в свою область
/// сразу, статичная ссылка «Кабинет» в шапке ведёт на этот маршрут для всех.
/// </summary>
[Authorize]
public class IndexModel(IBuyerAccountService buyerAccounts) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? Email { get; private set; }

    public string? Message { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (RedirectIfWrongRole() is { } redirect)
        {
            return redirect;
        }

        var profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        Email = profile.Email;
        Input.Name = profile.Name;
        Input.Phone = profile.Phone;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (RedirectIfWrongRole() is { } redirect)
        {
            return redirect;
        }

        var profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        Email = profile?.Email;

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await buyerAccounts.UpdateProfileAsync(CurrentUserId, Input.Name, Input.Phone, cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        Message = "Профиль обновлён.";
        return Page();
    }

    private IActionResult? RedirectIfWrongRole()
    {
        if (User.IsInRole(IdentityRoles.Seller))
        {
            return LocalRedirect("/cabinet");
        }

        if (User.IsInRole(IdentityRoles.Owner))
        {
            return LocalRedirect("/console");
        }

        // Профиль заказчика живёт в его кабинете — один очевидный адрес вместо второй копии формы.
        if (User.IsInRole(IdentityRoles.Buyer))
        {
            return LocalRedirect("/cabinet/customer/profile");
        }

        return null;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class InputModel
    {
        [Required]
        [Display(Name = "Имя")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Телефон")]
        public string? Phone { get; set; }
    }
}
