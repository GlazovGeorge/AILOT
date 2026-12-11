using System.Globalization;
using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Products;

public class EditModel(IProductAdminService productAdmin) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public ProductFormInputModel Input { get; set; } = new();

    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];

    public string CurrentSlug { get; private set; } = string.Empty;

    public bool IsConflict { get; private set; }

    public bool HiddenByOwner { get; private set; }

    public string HiddenReason { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var product = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);
        CurrentSlug = product.Slug;
        HiddenByOwner = product.HiddenByOwner;
        HiddenReason = product.HiddenReason;
        Input = new ProductFormInputModel
        {
            Name = product.Name,
            Sku = product.Sku,
            Slug = product.Slug,
            CategoryId = product.CategoryId,
            ShortDescription = product.ShortDescription,
            DescriptionHtml = product.DescriptionHtml,
            Price = (product.PriceKopecks / 100m).ToString("0.00", CultureInfo.InvariantCulture),
            StockQuantity = product.StockQuantity,
            Availability = product.Availability.ToString(),
            LeadTimeDays = product.LeadTimeDays,
            Manufacturer = product.Manufacturer,
            IsActive = product.IsActive,
            RowVersion = product.RowVersion,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);
        CurrentSlug = Input.Slug ?? string.Empty;
        var existingProduct = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        HiddenByOwner = existingProduct?.HiddenByOwner ?? false;
        HiddenReason = existingProduct?.HiddenReason ?? string.Empty;

        if (!RublesToKopecks.TryParse(Input.Price, out var priceKopecks, out var priceError))
        {
            ModelState.AddModelError(string.Empty, priceError!);
            return Page();
        }

        var result = await productAdmin.UpdateAsync(
            CurrentUserId, Id,
            new ProductInput(
                Input.Name ?? string.Empty, Input.Sku ?? string.Empty, Input.Slug ?? string.Empty,
                Input.CategoryId ?? 0, Input.ShortDescription ?? string.Empty, Input.DescriptionHtml ?? string.Empty,
                priceKopecks, Input.StockQuantity ?? 0, Input.IsActive,
                ParseAvailability(Input.Availability), Input.LeadTimeDays, Input.Manufacturer ?? string.Empty),
            Input.RowVersion, cancellationToken);

        if (result.Outcome == ProductOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ProductOperationOutcome.Conflict)
        {
            IsConflict = true;

            // Показываем текущую (серверную) версию токена для повторного сохранения — введённое
            // пользователем остаётся в форме. ModelState.Remove обязателен: asp-for рендерит
            // значение из ModelState (то, что реально пришло в POST), не из Input.RowVersion —
            // без сброса скрытое поле снова показало бы отправленный (уже устаревший) токен,
            // и повторное сохранение конфликтовало бы бесконечно.
            var current = await productAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
            if (current is not null)
            {
                Input.RowVersion = current.RowVersion;
                ModelState.Remove("Input.RowVersion");
            }

            return Page();
        }

        if (result.Outcome != ProductOperationOutcome.Success)
        {
            ModelState.AddModelError(string.Empty, string.Join(" ", result.Errors));
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("/Cabinet/Products/Index")
            : RedirectToPage("/Cabinet/Products/Edit", new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    /// <summary>Неизвестное значение формы — «со склада»: форма отдаёт два значения, чужое — не ошибка ввода, а подделка.</summary>
    private static AvailabilityMode ParseAvailability(string? value) =>
        string.Equals(value, nameof(AvailabilityMode.MadeToOrder), StringComparison.OrdinalIgnoreCase)
            ? AvailabilityMode.MadeToOrder
            : AvailabilityMode.InStock;
}
