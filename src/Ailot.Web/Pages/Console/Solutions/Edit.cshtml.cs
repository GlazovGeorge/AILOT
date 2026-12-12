using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Solutions;

/// <summary>
/// Правка карточки решения консолью: поля, цена, категория, разработчик-владелец, наличие,
/// производитель и реестровые атрибуты. Смена адреса и владельца проходит, но карточка
/// предупреждает о последствиях — это осознанные действия, а не повседневная правка.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsEdit)]
public class EditModel(
    IProductConsoleAdminService productConsoleAdmin, ISellerAdminService sellerAdmin,
    IProductAdminService productAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public uint RowVersion { get; set; }

    public int Id { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public string ProductSlug { get; private set; } = string.Empty;

    public bool HiddenByOwner { get; private set; }

    public string HiddenReason { get; private set; } = string.Empty;

    public bool VerifiedByOwner { get; private set; }

    public IReadOnlyList<SellerConsoleItem> Sellers { get; private set; } = [];

    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var product = await productConsoleAdmin.GetForEditAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(cancellationToken);
        FillFrom(product);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, string? action, CancellationToken cancellationToken)
    {
        var product = await productConsoleAdmin.GetForEditAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(cancellationToken);
        FillReadOnly(product);

        if (!RublesToKopecks.TryParse(Input.Price, out var priceKopecks, out var priceError))
        {
            ModelState.AddModelError(string.Empty, priceError!);
        }

        if (!ModelState.IsValid)
        {
            Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToList();
            return Page();
        }

        var result = await productConsoleAdmin.UpdateAsync(
            id,
            new ProductConsoleAdminInput(
                Input.Name, Input.Slug ?? string.Empty, Input.SellerId ?? 0, Input.CategoryId ?? 0,
                Input.Sku ?? string.Empty, Input.ShortDescription ?? string.Empty, Input.DescriptionHtml ?? string.Empty,
                priceKopecks, Input.StockQuantity ?? 0, Input.IsActive,
                ParseAvailability(Input.Availability), Input.LeadTimeDays, Input.Manufacturer ?? string.Empty,
                Input.Industry ?? string.Empty, Input.Stack ?? string.Empty, Input.Maturity ?? string.Empty,
                Input.Limitations ?? string.Empty),
            RowVersion, CurrentUserId, ActingUserName, cancellationToken);

        if (result.Outcome == ProductConsoleAdminOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ProductConsoleAdminOutcome.Conflict)
        {
            IsConflict = true;
            var current = await productConsoleAdmin.GetForEditAsync(id, cancellationToken);
            if (current is null)
            {
                return NotFound();
            }

            RowVersion = current.RowVersion;
            FillReadOnly(current);
            return Page();
        }

        if (result.Outcome != ProductConsoleAdminOutcome.Success)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Details", new { id })
            : RedirectToPage("./Edit", new { id });
    }

    private async Task LoadOptionsAsync(CancellationToken cancellationToken)
    {
        Sellers = (await sellerAdmin.ListAllAsync(cancellationToken)).OrderBy(s => s.Name).ToList();
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);
    }

    private void FillFrom(ProductConsoleAdminEdit product)
    {
        Input = new InputModel
        {
            Name = product.Name,
            Slug = product.Slug,
            SellerId = product.SellerId,
            CategoryId = product.CategoryId,
            Sku = product.Sku,
            ShortDescription = product.ShortDescription,
            DescriptionHtml = product.DescriptionHtml,
            Price = (product.PriceKopecks / 100m).ToString("0.##"),
            StockQuantity = product.StockQuantity,
            Availability = product.Availability.ToString(),
            LeadTimeDays = product.LeadTimeDays,
            Manufacturer = product.Manufacturer,
            Industry = product.Industry,
            Stack = product.Stack,
            Maturity = product.Maturity,
            Limitations = product.Limitations,
            IsActive = product.IsActive,
        };
        RowVersion = product.RowVersion;
        FillReadOnly(product);
    }

    private void FillReadOnly(ProductConsoleAdminEdit product)
    {
        Id = product.Id;
        ProductName = product.Name;
        ProductSlug = product.Slug;
        HiddenByOwner = product.HiddenByOwner;
        HiddenReason = product.HiddenReason;
        VerifiedByOwner = product.VerifiedByOwner;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    /// <summary>Неизвестное значение формы — «со склада»: форма отдаёт два значения, чужое — подделка.</summary>
    private static AvailabilityMode ParseAvailability(string? value) =>
        string.Equals(value, nameof(AvailabilityMode.MadeToOrder), StringComparison.OrdinalIgnoreCase)
            ? AvailabilityMode.MadeToOrder
            : AvailabilityMode.InStock;

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string? Slug { get; set; }

        public int? SellerId { get; set; }

        public int? CategoryId { get; set; }

        public string? Sku { get; set; }

        public string? ShortDescription { get; set; }

        public string? DescriptionHtml { get; set; }

        public string? Price { get; set; }

        public int? StockQuantity { get; set; }

        public string? Availability { get; set; } = nameof(AvailabilityMode.InStock);

        public int? LeadTimeDays { get; set; }

        public string? Manufacturer { get; set; }

        public string? Industry { get; set; }

        public string? Stack { get; set; }

        public string? Maturity { get; set; }

        public string? Limitations { get; set; }

        public bool IsActive { get; set; }
    }
}
