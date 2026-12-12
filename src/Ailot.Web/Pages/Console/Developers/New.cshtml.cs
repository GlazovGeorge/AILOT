using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Developers;

/// <summary>
/// Создание разработчика консолью: профиль, адрес страницы и вход в кабинет создаются сразу —
/// без отдельной заявки, которую пришлось бы тут же одобрять. Разработчик создаётся активным,
/// его учётная запись уже существует и почта подтверждена.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersManage)]
public class NewModel(ISellerAdminService sellerAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToList();
            return Page();
        }

        var result = await sellerAdmin.CreateAsync(
            new SellerCreateInput(
                Input.Name, Input.Slug ?? string.Empty, Input.Email, Input.Password, Input.Description ?? string.Empty,
                Input.Industries, Input.Stack, Input.PaymentTerms ?? string.Empty, Input.DeliveryTerms ?? string.Empty),
            CurrentUserId, ActingUserName, cancellationToken);

        if (result.Outcome == SellerConsoleOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != SellerConsoleOperationOutcome.Success)
        {
            Errors = result.Errors;
            return Page();
        }

        return RedirectToPage("./Details", new { id = result.SellerId });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    /// <summary>Поля формы. Пароль в объект попадает только на время запроса — нигде не хранится.</summary>
    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string? Slug { get; set; }

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? Industries { get; set; }

        public string? Stack { get; set; }

        public string? PaymentTerms { get; set; }

        public string? DeliveryTerms { get; set; }
    }
}
