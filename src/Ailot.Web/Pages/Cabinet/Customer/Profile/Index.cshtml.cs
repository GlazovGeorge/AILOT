using System.ComponentModel.DataAnnotations;
using Ailot.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Customer.Profile;

/// <summary>Профиль заказчика: имя и телефон клиентской записи; почта — только для чтения.</summary>
[Authorize(Roles = Ailot.Infrastructure.Identity.IdentityRoles.Buyer)]
public sealed class IndexModel(IBuyerAccountService buyerAccounts) : CustomerCabinetPageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public BuyerProfile? Profile { get; private set; }

    public string? Email { get; private set; }

    public DateTime? CreatedAtUtc { get; private set; }

    public bool IsBlocked { get; private set; }

    public string? Message { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Profile is null)
        {
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await buyerAccounts.UpdateProfileAsync(
            CurrentUserId, (Input.Name ?? string.Empty).Trim(), NormalizePhone(Input.Phone), cancellationToken);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return Page();
        }

        Message = "Профиль обновлён.";
        var refreshed = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        Profile = refreshed;
        Email = refreshed?.Email;
        if (refreshed is not null)
        {
            Input = new InputModel { Name = refreshed.Name, Phone = refreshed.Phone };
        }

        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Profile = await buyerAccounts.GetProfileAsync(CurrentUserId, cancellationToken);
        Email = Profile?.Email;
        CreatedAtUtc = Profile?.ConsentAtUtc;
        IsBlocked = Profile?.IsBlocked ?? false;
        if (Profile is not null && Input.Name.Length == 0 && Input.Phone is null)
        {
            Input = new InputModel { Name = Profile.Name, Phone = Profile.Phone };
        }
    }

    private static string? NormalizePhone(string? phone) => string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    public sealed class InputModel
    {
        [Required(ErrorMessage = "Укажите имя")]
        [Display(Name = "Имя")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Телефон")]
        public string? Phone { get; set; }
    }
}
