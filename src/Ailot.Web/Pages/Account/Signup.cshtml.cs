using System.ComponentModel.DataAnnotations;
using Ailot.Application;
using Ailot.Web.Routing;
using Ailot.Web.Analyst;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace Ailot.Web.Pages.Account;

[AllowAnonymous]
[EnableRateLimiting("registration")]
public class SignupModel(
    IBuyerRegistrationService registrationService, IEmailSender emailSender, ISettingsStore settings,
    IReferralTracker referrals, IConfiguration configuration, AnalystReportStore reportStore)
    : PageModel
{
    private const string DefaultConsentText =
        "Соглашаюсь на обработку персональных данных в соответствии с политикой конфиденциальности.";

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public string ConsentText { get; private set; } = DefaultConsentText;
    public bool HasPendingAnalysis => reportStore.HasPendingReport(HttpContext);
    public bool BonusAvailable => RegistrationBonus.IsAvailableAt(DateTimeOffset.UtcNow);

    /// <summary>
    /// Ссылка подтверждения, показанная прямо на странице, когда почта на стенде не настроена:
    /// заглушка <c>IEmailSender</c> только пишет в лог, письмо не уходит, а без подтверждения
    /// покупатель не может войти — регистрация превращалась бы в тупик. Показывается только
    /// созданной учётной записи и только при пустом <c>Email:Host</c>.
    /// </summary>
    public string? ConfirmationUrl { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ConsentText = await settings.GetAsync("Checkout:ConsentText", cancellationToken) ?? DefaultConsentText;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ConsentText = await settings.GetAsync("Checkout:ConsentText", cancellationToken) ?? DefaultConsentText;

        if (!string.IsNullOrEmpty(Input.Website))
        {
            // Ловушка-honeypot заполнена — молчаливый отказ: та же страница, как при успехе,
            // ничего не создаём.
            Submitted = true;
            return Page();
        }

        if (!Input.Consent)
        {
            ModelState.AddModelError(nameof(Input.Consent), "Нужно подтвердить согласие на обработку данных.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var referralProgramId = await ReferralLink.ResolveProgramIdAsync(HttpContext, referrals);
        var result = await registrationService.RegisterAsync(
            Input.Name, Input.Email, Input.Password, referralProgramId, cancellationToken);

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
            if (result.UserId is not null) await reportStore.ClaimAsync(HttpContext, result.UserId, cancellationToken);
            var confirmationUrl = Url.Page(
                "/Account/ConfirmEmail", pageHandler: null,
                values: new { userId = result.UserId, token = result.EmailConfirmationToken },
                protocol: Request.Scheme)!;

            var emailConfigured = !string.IsNullOrWhiteSpace(configuration["Email:Host"]);
            await emailSender.SendAsync(
                Input.Email,
                "Подтвердите почту",
                $"<p>Чтобы подтвердить почту и войти в личный кабинет, перейдите по ссылке:</p>"
                    + $"<p><a href=\"{confirmationUrl}\">{confirmationUrl}</a></p>",
                cancellationToken);

            // Почта на стенде не настроена — письмо не ушло, ссылку показываем на странице:
            // иначе подтверждение недоступно и регистрация упирается в тупик.
            if (!emailConfigured)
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
        [Display(Name = "Имя")]
        public string Name { get; set; } = string.Empty;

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

        /// <summary>Проверяется вручную в обработчике — сообщение должно указывать на чекбокс, не на форму целиком.</summary>
        public bool Consent { get; set; }

        /// <summary>
        /// Ловушка-honeypot: реальный посетитель это поле не видит и не заполняет, а значит,
        /// оно должно оставаться необязательным (не non-nullable — иначе ASP.NET Core неявно
        /// требует его заполнить, и форма отклоняет честную пустую отправку).
        /// </summary>
        public string? Website { get; set; }
    }
}
