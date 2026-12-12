using System.ComponentModel.DataAnnotations;
using Ailot.Application;
using Ailot.Web.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Ailot.Web.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting("registration")]
public class RegisterModel(
    ISellerRegistrationService registrationService, IEmailSender emailSender, IReferralTracker referrals,
    IConfiguration configuration)
    : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    /// <summary>
    /// Ссылка подтверждения, показанная прямо на странице, когда почта на стенде не настроена:
    /// заглушка <c>IEmailSender</c> пишет только в лог, письма нет. Показывается только созданной
    /// учётной записи и только при пустом <c>Email:Host</c>.
    /// </summary>
    public string? ConfirmationUrl { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(Input.Website))
        {
            // Ловушка-honeypot заполнена — молчаливый отказ: та же страница, как при успехе,
            // ничего не создаём.
            Submitted = true;
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var referralProgramId = await ReferralLink.ResolveProgramIdAsync(HttpContext, referrals);
        var result = await registrationService.RegisterAsync(
            Input.SellerName, Input.Email, Input.Password, Input.Description ?? string.Empty, referralProgramId,
            cancellationToken);

        if (result.ValidationErrors.Count > 0)
        {
            foreach (var error in result.ValidationErrors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        if (result.AccountCreated)
        {
            var confirmationUrl = Url.Page(
                "/Account/ConfirmEmail", pageHandler: null,
                values: new { userId = result.UserId, token = result.EmailConfirmationToken },
                protocol: Request.Scheme)!;

            await emailSender.SendAsync(
                Input.Email,
                "Подтвердите почту — заявка продавца",
                $"<p>Чтобы подтвердить почту и отправить заявку на рассмотрение, перейдите по ссылке:</p>"
                    + $"<p><a href=\"{confirmationUrl}\">{confirmationUrl}</a></p>",
                cancellationToken);

            // Без SMTP письмо не уходит — ссылка показывается на странице, иначе заявку не подтвердить.
            if (string.IsNullOrWhiteSpace(configuration["Email:Host"]))
            {
                ConfirmationUrl = confirmationUrl;
            }
        }

        // Тот же ответ, если адрес уже занят — анти-энумерация; вызывающий не отличит один случай от другого.
        Submitted = true;
        return Page();
    }

    public sealed class InputModel
    {
        [Required]
        [Display(Name = "Название")]
        public string SellerName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>Необязательное — можно дополнить позже, в профиле кабинета.</summary>
        [Display(Name = "Короткое описание")]
        public string? Description { get; set; }

        /// <summary>
        /// Ловушка-honeypot: реальный посетитель это поле не видит и не заполняет, а значит,
        /// оно должно оставаться необязательным (не non-nullable — иначе ASP.NET Core неявно
        /// требует его заполнить, и форма отклоняет честную пустую отправку).
        /// </summary>
        public string? Website { get; set; }
    }
}
