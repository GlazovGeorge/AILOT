using System.ComponentModel.DataAnnotations;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Analyst;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<ApplicationUser> signInManager, AilotDbContext db, IConsoleAccess consoleAccess, AnalystReportStore reportStore)
    : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    /// <summary>
    /// Отличает границу доступа (блокировка, неподтверждённая почта) от ошибки ввода
    /// (неверная пара) — разметка красит их по-разному, не только цветом.
    /// </summary>
    public bool IsAccessDenied { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await signInManager.UserManager.FindByEmailAsync(Input.Email);

            // Identity сам не блокирует вход неподтверждённым (RequireConfirmedAccount = false —
            // продавцу это не мешает, его пускают до подтверждения на страницу статуса заявки);
            // у покупателя до подтверждения ещё нет привязанной клиентской записи, поэтому вход
            // явно отклоняется здесь, а не падает 404 на /account.
            if (user is not null && !user.EmailConfirmed
                && await signInManager.UserManager.IsInRoleAsync(user, IdentityRoles.Buyer))
            {
                await signInManager.SignOutAsync();
                ErrorMessage = "Подтвердите почту по ссылке из письма — до этого вход недоступен.";
                IsAccessDenied = true;
                return Page();
            }

            // Клиентская запись покупателя заблокирована консолью — вход отклоняется так же, как
            // неподтверждённой почте: сессия не остаётся открытой.
            if (user is not null
                && await db.Customers.AsNoTracking().AnyAsync(c => c.UserId == user.Id && c.Status == CustomerStatus.Blocked))
            {
                await signInManager.SignOutAsync();
                ErrorMessage = "Учётная запись заблокирована площадкой — вход недоступен. Если вы считаете это ошибкой, напишите площадке.";
                IsAccessDenied = true;
                return Page();
            }

            // Продавец не в Active (заявка ещё на рассмотрении, отклонена или заблокирован) —
            // на страницу статуса, а не туда, куда он шёл: /cabinet его всё равно не пустит.
            var sellerState = user is null
                ? null
                : await db.Sellers.AsNoTracking()
                    .Where(s => s.UserId == user.Id)
                    .Select(s => (SellerState?)s.State)
                    .FirstOrDefaultAsync();

            if (sellerState is not null and not SellerState.Active)
            {
                return LocalRedirect("/account/pending");
            }

            if (user is not null && await signInManager.UserManager.IsInRoleAsync(user, IdentityRoles.Buyer)
                && await reportStore.ClaimAsync(HttpContext, user.Id, HttpContext.RequestAborted))
            {
                return LocalRedirect("/cabinet/customer/analyst");
            }

            if (Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl!);
            }

            if (sellerState is SellerState.Active)
            {
                return LocalRedirect("/cabinet");
            }

            if (await signInManager.UserManager.IsInRoleAsync(user!, IdentityRoles.Owner))
            {
                return LocalRedirect("/console");
            }

            // Сотрудник команды входит в свой кабинет — тот же /console, но с меню и сводкой
            // под свою роль. Проверка после владельца: владелец в модели ролей команды не состоит.
            if (await consoleAccess.IsConsoleUserAsync(user!.Id, HttpContext.RequestAborted))
            {
                return LocalRedirect("/console");
            }

            if (await signInManager.UserManager.IsInRoleAsync(user!, IdentityRoles.Buyer))
            {
                // Кабинет заказчика — один адрес входа, профиль и заявки внутри него.
                return LocalRedirect("/cabinet");
            }

            return LocalRedirect("/");
        }

        IsAccessDenied = result.IsLockedOut;
        ErrorMessage = result.IsLockedOut
            ? "Слишком много неудачных попыток — учётная запись временно заблокирована."
            : "Неверная почта или пароль.";
        return Page();
    }

    public sealed class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
