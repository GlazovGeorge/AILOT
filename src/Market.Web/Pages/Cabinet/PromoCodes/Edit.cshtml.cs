using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.Formatting;
using Market.Web.Pages.Cabinet.Promotions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.PromoCodes;

public class EditModel(IPromoCodeAdminService promoCodes) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public PromoCodeAdminItem? Item { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Item = await promoCodes.GetAsync(CurrentUserId, Id, cancellationToken);
        if (Item is null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            FromLocal = Item.FromUtc.ToProjectTime(),
            ToLocal = Item.ToUtc.ToProjectTime(),
            DiscountType = Item.DiscountType,
            ValuePercent = Item.DiscountType == DiscountType.Percent ? (int)Item.Value : null,
            ValueAmountRubles = Item.DiscountType == DiscountType.Amount ? (Item.Value / 100m).ToString("0.00") : null,
            MaxUses = Item.MaxUses,
            Comment = Item.Comment,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        if (!PromotionValueInput.TryResolve(Input.DiscountType, Input.ValuePercent, Input.ValueAmountRubles, out var value, out var valueError))
        {
            ErrorMessage = valueError;
            return RedirectToPage("./Edit", new { id = Id });
        }

        var input = new PromoCodeInput(
            null, Input.FromLocal.ToUtc(), Input.ToLocal.ToUtc(), Input.DiscountType, value, Input.MaxUses ?? 0, Input.Comment);
        var result = await promoCodes.UpdateAsync(CurrentUserId, Id, input, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostActivateAsync(CancellationToken cancellationToken)
    {
        await promoCodes.ActivateAsync(CurrentUserId, Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken)
    {
        await promoCodes.DeactivateAsync(CurrentUserId, Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    public sealed class InputModel
    {
        public DateTime FromLocal { get; set; }

        public DateTime ToLocal { get; set; }

        public DiscountType DiscountType { get; set; } = DiscountType.Percent;

        public int? ValuePercent { get; set; }

        public string? ValueAmountRubles { get; set; }

        public int? MaxUses { get; set; }

        public string? Comment { get; set; }
    }
}
