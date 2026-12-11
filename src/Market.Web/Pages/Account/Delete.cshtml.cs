using System.ComponentModel.DataAnnotations;
using Market.Application;
using Market.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Account;

/// <summary>
/// Самостоятельное удаление учётной записи покупателя. Подтверждение — паролем, не именем
/// (в отличие от удаления клиента в консоли: там подтверждает не сам клиент).
/// </summary>
[Authorize]
public class DeleteModel(
    IBuyerAccountService buyerAccounts, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? Error { get; private set; }

    public IActionResult OnGet() => RedirectIfWrongRole() ?? Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (RedirectIfWrongRole() is { } redirect)
        {
            return redirect;
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        // Блокировка не снимается самоудалением (решение владельца 2026-10-02): иначе вместе с
        // клиентской записью исчезли бы её причина и сам факт, а на ту же почту можно было бы
        // зарегистрироваться заново с чистой записью.
        if ((await buyerAccounts.GetProfileAsync(user.Id, cancellationToken)) is { IsBlocked: true })
        {
            Error = "Учётная запись заблокирована площадкой — удалить её можно только через площадку.";
            return Page();
        }

        if (!await userManager.CheckPasswordAsync(user, Input.Password))
        {
            Error = "Неверный пароль — удаление отклонено.";
            return Page();
        }

        await buyerAccounts.DeleteCustomerAsync(user.Id, cancellationToken);
        await userManager.DeleteAsync(user);
        await signInManager.SignOutAsync();

        return LocalRedirect("/");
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

        return null;
    }

    public sealed class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
