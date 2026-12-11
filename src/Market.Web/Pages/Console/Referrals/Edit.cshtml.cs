using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Market.Web.Formatting;
using Market.Web.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Referrals;

/// <summary>Карточка реферальной программы: ссылка, статистика, поля, включение, перевыпуск кода.</summary>
[ConsolePermission(ConsolePermissions.ReferralsEdit)]
public class EditModel(IReferralAdminService referrals) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public ReferralForm Input { get; set; } = new();

    /// <summary>Подтверждение перевыпуска: прежние ссылки перестанут работать.</summary>
    [BindProperty]
    public bool ConfirmReissue { get; set; }

    public ReferralProgramItem? Program { get; private set; }

    public string Link { get; private set; } = string.Empty;

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken))
        {
            return NotFound();
        }

        Input = new ReferralForm
        {
            Name = Program!.Name,
            AttributionDays = Program.AttributionDays,
            From = Program.FromUtc?.ToProjectTime(),
            To = Program.ToUtc?.ToProjectTime(),
            Comment = Program.Comment,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await referrals.UpdateAsync(Id, Input.ToInput(), CurrentUserId, ActingUserName, cancellationToken);
        return await AfterAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostActivateAsync(CancellationToken cancellationToken) =>
        await AfterAsync(await referrals.ActivateAsync(Id, CurrentUserId, ActingUserName, cancellationToken), cancellationToken, keepInput: false);

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken) =>
        await AfterAsync(await referrals.DeactivateAsync(Id, CurrentUserId, ActingUserName, cancellationToken), cancellationToken, keepInput: false);

    public async Task<IActionResult> OnPostReissueAsync(CancellationToken cancellationToken)
    {
        if (!ConfirmReissue)
        {
            Errors = ["Отметьте, что прежние ссылки перестанут работать, — без этого код не перевыпускается."];
            return await RedisplayAsync(cancellationToken, keepInput: false);
        }

        return await AfterAsync(await referrals.ReissueCodeAsync(Id, CurrentUserId, ActingUserName, cancellationToken), cancellationToken, keepInput: false);
    }

    private async Task<IActionResult> AfterAsync(ReferralOperationResult result, CancellationToken cancellationToken, bool keepInput = true)
    {
        if (result.Succeeded)
        {
            return RedirectToPage("./Edit", new { id = Id });
        }

        Errors = result.Errors;
        return await RedisplayAsync(cancellationToken, keepInput);
    }

    private async Task<IActionResult> RedisplayAsync(CancellationToken cancellationToken, bool keepInput)
    {
        if (!await LoadAsync(cancellationToken))
        {
            return NotFound();
        }

        if (!keepInput)
        {
            Input = new ReferralForm
            {
                Name = Program!.Name,
                AttributionDays = Program.AttributionDays,
                From = Program.FromUtc?.ToProjectTime(),
                To = Program.ToUtc?.ToProjectTime(),
                Comment = Program.Comment,
            };
        }

        return Page();
    }

    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        Program = await referrals.GetAsync(Id, cancellationToken);
        if (Program is null)
        {
            return false;
        }

        Link = $"{Request.Scheme}://{Request.Host}/?{ReferralLink.QueryParameter}={Program.Code}";
        return true;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
