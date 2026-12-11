using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Products;

public class NewModel(IProductAdminService productAdmin) : PageModel
{
    [BindProperty]
    public ProductFormInputModel Input { get; set; } = new();

    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);

        if (!RublesToKopecks.TryParse(Input.Price, out var priceKopecks, out var priceError))
        {
            ModelState.AddModelError(string.Empty, priceError!);
            return Page();
        }

        var result = await productAdmin.CreateAsync(
            CurrentUserId,
            new ProductInput(
                Input.Name ?? string.Empty, Input.Sku ?? string.Empty, Input.Slug ?? string.Empty,
                Input.CategoryId ?? 0, Input.ShortDescription ?? string.Empty, Input.DescriptionHtml ?? string.Empty,
                priceKopecks, Input.StockQuantity ?? 0, IsActive: true,
                ParseAvailability(Input.Availability), Input.LeadTimeDays, Input.Manufacturer ?? string.Empty),
            cancellationToken);

        if (result.Outcome != ProductOperationOutcome.Success)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("/Cabinet/Products/Index")
            : RedirectToPage("/Cabinet/Products/Edit", new { id = result.ProductId });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    /// <summary>Неизвестное значение формы — «со склада»: форма отдаёт два значения, чужое — не ошибка ввода, а подделка.</summary>
    private static AvailabilityMode ParseAvailability(string? value) =>
        string.Equals(value, nameof(AvailabilityMode.MadeToOrder), StringComparison.OrdinalIgnoreCase)
            ? AvailabilityMode.MadeToOrder
            : AvailabilityMode.InStock;
}
