using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.Formatting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Promotions;

public class IndexModel(IPromotionAdminService promotionAdmin) : PageModel
{
    public IReadOnlyList<PromotionAdminItem> Rows { get; private set; } = [];

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await promotionAdmin.ListAsync(CurrentUserId, cancellationToken);
    }

    public async Task<IActionResult> OnPostAddAsync(CancellationToken cancellationToken)
    {
        if (!PromotionValueInput.TryResolve(Input.DiscountType, Input.ValuePercent, Input.ValueAmountRubles, out var value, out var valueError))
        {
            ErrorMessage = valueError;
            return RedirectToPage("./Index");
        }

        var input = new PromotionInput(Input.Name, Input.FromLocal.ToUtc(), Input.ToLocal.ToUtc(), Input.DiscountType, value);
        var result = await promotionAdmin.CreateAsync(CurrentUserId, input, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage("./Index");
        }

        return RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    public async Task<IActionResult> OnPostActivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await promotionAdmin.ActivateAsync(CurrentUserId, id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var result = await promotionAdmin.DeactivateAsync(CurrentUserId, id, CurrentUserId, ActingUserName, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(PromotionOperationResult result)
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
        public string Name { get; set; } = string.Empty;

        public DateTime FromLocal { get; set; }

        public DateTime ToLocal { get; set; }

        public DiscountType DiscountType { get; set; } = DiscountType.Percent;

        public int? ValuePercent { get; set; }

        public string? ValueAmountRubles { get; set; }
    }
}
