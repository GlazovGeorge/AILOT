using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Market.Web.Formatting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Referrals;

/// <summary>Новая реферальная программа — код выпускается сервером, случайный.</summary>
[ConsolePermission(ConsolePermissions.ReferralsEdit)]
public class NewModel(IReferralAdminService referrals) : PageModel
{
    /// <summary>Срок атрибуции, предложенный новой программе, — владелец меняет его в форме.</summary>
    private const int SuggestedAttributionDays = 30;

    [BindProperty]
    public ReferralForm Input { get; set; } = new() { AttributionDays = SuggestedAttributionDays };

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        var result = await referrals.CreateAsync(Input.ToInput(), userId, User.Identity?.Name ?? userId, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        return RedirectToPage("./Edit", new { id = result.CreatedId });
    }
}

/// <summary>Поля формы программы — время в зоне проекта, в службу уходит UTC.</summary>
public sealed class ReferralForm
{
    public string Name { get; set; } = string.Empty;

    public int AttributionDays { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public string? Comment { get; set; }

    public ReferralProgramInput ToInput() => new(Name, AttributionDays, From?.ToUtc(), To?.ToUtc(), Comment);
}
