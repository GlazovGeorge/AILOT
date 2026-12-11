using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.Formatting;
using Market.Web.Pages.Cabinet.Promotions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.PromoCodes;

public class IndexModel(IPromoCodeAdminService promoCodes) : PageModel
{
    public IReadOnlyList<PromoCodeAdminItem> Rows { get; private set; } = [];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await promoCodes.ListAsync(CurrentUserId, cancellationToken);
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (!PromotionValueInput.TryResolve(Input.DiscountType, Input.ValuePercent, Input.ValueAmountRubles, out var value, out var valueError))
        {
            ErrorMessage = valueError;
            return RedirectToPage("./Index");
        }

        var input = new PromoCodeInput(
            Input.Code, Input.FromLocal.ToUtc(), Input.ToLocal.ToUtc(), Input.DiscountType, value, Input.MaxUses ?? 0, Input.Comment);
        var result = await promoCodes.CreateAsync(CurrentUserId, input, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage("./Index");
        }

        return RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    public async Task<IActionResult> OnPostActivateAsync(int id, CancellationToken cancellationToken) =>
        ApplyResult(await promoCodes.ActivateAsync(CurrentUserId, id, CurrentUserId, ActingUserName, cancellationToken));

    public async Task<IActionResult> OnPostDeactivateAsync(int id, CancellationToken cancellationToken) =>
        ApplyResult(await promoCodes.DeactivateAsync(CurrentUserId, id, CurrentUserId, ActingUserName, cancellationToken));

    private IActionResult ApplyResult(PromoCodeOperationResult result)
    {
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    public sealed class InputModel
    {
        public string? Code { get; set; }

        public DateTime FromLocal { get; set; }

        public DateTime ToLocal { get; set; }

        public DiscountType DiscountType { get; set; } = DiscountType.Percent;

        public int? ValuePercent { get; set; }

        public string? ValueAmountRubles { get; set; }

        public int? MaxUses { get; set; }

        public string? Comment { get; set; }
    }
}
