using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Identity;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console;

/// <summary>
/// Смена временного пароля сотрудника — отдельно от <c>/Account/ChangePassword</c> (её код
/// не трогаем), потому что здесь нужно ещё снять претензию
/// <see cref="IConsoleEmployeeAdminService.MustChangePasswordClaimType"/>, иначе фильтр консоли
/// вернёт сюда же сразу после смены.
/// </summary>
[ConsoleUserOnly]
public class ChangePasswordModel(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? Message { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        var claim = User.FindFirst(IConsoleEmployeeAdminService.MustChangePasswordClaimType);
        if (claim is not null)
        {
            await userManager.RemoveClaimAsync(user, claim);
        }

        await signInManager.RefreshSignInAsync(user);
        Message = "Пароль изменён.";
        return RedirectToPage("/Console/Index");
    }

    public sealed class InputModel
    {
        [Required]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
