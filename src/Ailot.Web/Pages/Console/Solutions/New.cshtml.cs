using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Solutions;

/// <summary>
/// Создание решения консолью владельца: карточка заводится сразу у выбранного активного
/// разработчика. Фотографии и варианты — отдельными экранами кабинета разработчика после
/// сохранения, здесь только состав карточки.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsEdit)]
public class NewModel(
    IProductConsoleAdminService productConsoleAdmin, ISellerAdminService sellerAdmin,
    IProductAdminService productAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<SellerConsoleItem> Sellers { get; private set; } = [];

    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task OnGetAsync(int? sellerId, CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);
        Input.SellerId = sellerId;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);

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

        var result = await productConsoleAdmin.CreateAsync(
            new ProductConsoleAdminInput(
                Input.Name, Input.Slug ?? string.Empty, Input.SellerId ?? 0, Input.CategoryId ?? 0,
                Input.Sku ?? string.Empty, Input.ShortDescription ?? string.Empty, Input.DescriptionHtml ?? string.Empty,
                priceKopecks, Input.StockQuantity ?? 0, Input.IsActive,
                ParseAvailability(Input.Availability), Input.LeadTimeDays, Input.Manufacturer ?? string.Empty,
                Input.Industry ?? string.Empty, Input.Stack ?? string.Empty, Input.Maturity ?? string.Empty,
                Input.Limitations ?? string.Empty),
            CurrentUserId, ActingUserName, cancellationToken);

        if (result.Outcome == ProductConsoleAdminOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductConsoleAdminOutcome.Success)
        {
            Errors = result.Errors;
            return Page();
        }

        return RedirectToPage("./Details", new { id = result.ProductId });
    }

    private async Task LoadOptionsAsync(CancellationToken cancellationToken)
    {
        Sellers = (await sellerAdmin.ListAllAsync(cancellationToken))
            .Where(s => s.State == SellerState.Active)
            .OrderBy(s => s.Name)
            .ToList();
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);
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

        public bool IsActive { get; set; } = true;
    }
}
