using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.Formatting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Promotions;

public class EditModel(IPromotionAdminService promotionAdmin, IProductAdminService productAdmin) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public PromotionDetails? Promotion { get; private set; }

    public IReadOnlyList<ProductAdminItem> SearchResults { get; private set; } = [];

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Promotion = await promotionAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (Promotion is null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            Name = Promotion.Name,
            FromLocal = Promotion.FromUtc.ToProjectTime(),
            ToLocal = Promotion.ToUtc.ToProjectTime(),
            DiscountType = Promotion.DiscountType,
            ValuePercent = Promotion.DiscountType == DiscountType.Percent ? (int)Promotion.Value : null,
            ValueAmountRubles = Promotion.DiscountType == DiscountType.Amount
                ? (Promotion.Value / 100m).ToString("0.00")
                : null,
        };

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var page = await productAdmin.ListAsync(CurrentUserId, Search, 1, cancellationToken);
            SearchResults = page.Items;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        if (!PromotionValueInput.TryResolve(Input.DiscountType, Input.ValuePercent, Input.ValueAmountRubles, out var value, out var valueError))
        {
            ErrorMessage = valueError;
            return RedirectToPage("./Edit", new { id = Id });
        }

        var input = new PromotionInput(Input.Name, Input.FromLocal.ToUtc(), Input.ToLocal.ToUtc(), Input.DiscountType, value);
        var result = await promotionAdmin.UpdateAsync(CurrentUserId, Id, input, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostActivateAsync(CancellationToken cancellationToken)
    {
        await promotionAdmin.ActivateAsync(CurrentUserId, Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken)
    {
        await promotionAdmin.DeactivateAsync(CurrentUserId, Id, CurrentUserId, ActingUserName, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostAddProductAsync(int productId, CancellationToken cancellationToken)
    {
        var result = await promotionAdmin.AddProductAsync(CurrentUserId, Id, productId, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id, search = Search });
    }

    public async Task<IActionResult> OnPostRemoveProductAsync(int promotionProductId, CancellationToken cancellationToken)
    {
        var result = await promotionAdmin.RemoveProductAsync(CurrentUserId, Id, promotionProductId, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage("./Edit", new { id = Id });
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
