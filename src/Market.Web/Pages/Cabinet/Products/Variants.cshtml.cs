using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Products;

public class VariantsModel(IProductVariantAdminService variantAdmin) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? EditId { get; set; }

    [BindProperty]
    public CreateInputModel CreateInput { get; set; } = new();

    [BindProperty]
    public EditInputModel EditInput { get; set; } = new();

    public ProductVariantsView View { get; private set; } = new(0, string.Empty, []);

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var view = await variantAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (view is null)
        {
            return NotFound();
        }

        View = view;

        var editing = EditId is { } editId ? view.Variants.FirstOrDefault(v => v.Id == editId) : null;
        if (editing is not null)
        {
            EditInput = new EditInputModel
            {
                Id = editing.Id,
                Name = editing.Name,
                Price = (editing.PriceKopecks / 100m).ToString("0.00"),
                StockQuantity = editing.StockQuantity,
            };
        }
        else
        {
            EditId = null;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        if (!RublesToKopecks.TryParse(CreateInput.Price, out var priceKopecks, out var priceError))
        {
            ErrorMessage = priceError;
            return RedirectToPage(new { id = Id });
        }

        var result = await variantAdmin.CreateAsync(
            CurrentUserId, Id,
            new VariantInput(CreateInput.Code ?? string.Empty, CreateInput.Name ?? string.Empty, priceKopecks, CreateInput.StockQuantity ?? 0),
            cancellationToken);
        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        if (!RublesToKopecks.TryParse(EditInput.Price, out var priceKopecks, out var priceError))
        {
            ErrorMessage = priceError;
            return RedirectToPage(new { id = Id, editId = EditInput.Id });
        }

        var result = await variantAdmin.UpdateAsync(
            CurrentUserId, Id, EditInput.Id,
            new VariantUpdateInput(EditInput.Name ?? string.Empty, priceKopecks, EditInput.StockQuantity ?? 0),
            cancellationToken);

        if (result.Outcome == ProductVariantOutcome.ValidationFailed)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage(new { id = Id, editId = EditInput.Id });
        }

        return ApplyResult(result);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int variantId, CancellationToken cancellationToken)
    {
        var result = await variantAdmin.DeleteAsync(CurrentUserId, Id, variantId, cancellationToken);
        return ApplyResult(result);
    }

    private IActionResult ApplyResult(ProductVariantOperationResult result)
    {
        if (result.Outcome == ProductVariantOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductVariantOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class CreateInputModel
    {
        public string? Code { get; set; }

        public string? Name { get; set; }

        public string? Price { get; set; }

        public int? StockQuantity { get; set; }
    }

    public sealed class EditInputModel
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Price { get; set; }

        public int? StockQuantity { get; set; }
    }
}
