using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

/// <summary>
/// Блокировка клиента — критичное действие: причина обязательна, подтверждение вводом имени
/// (тот же каркас, что удаление). Токен записи снимается при открытии страницы: если клиента
/// успели изменить, действие отклоняется сообщением, а не перезаписывает чужую правку.
/// </summary>
[ConsolePermission(ConsolePermissions.CustomersBlock)]
public class BlockModel(ICustomerConsoleService customerConsole) : PageModel
{
    public string CustomerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string Reason { get; set; } = string.Empty;

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    [BindProperty]
    public uint RowVersion { get; set; }

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        if (customer.Status != CustomerStatus.Active)
        {
            return RedirectToPage("./Edit", new { id });
        }

        Id = id;
        CustomerName = customer.Name;
        RowVersion = customer.RowVersion;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        Id = id;
        CustomerName = customer.Name;

        if (string.IsNullOrWhiteSpace(Reason))
        {
            Error = "Укажите причину блокировки.";
            return Page();
        }

        if (!string.Equals(Confirmation, customer.Name, StringComparison.Ordinal))
        {
            Error = "Введённое имя не совпадает — блокировка отклонена.";
            return Page();
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await customerConsole.BlockAsync(id, Reason, RowVersion, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            if (result.Conflict)
            {
                // Подтверждение относилось к устаревшей версии записи — берём свежий токен,
                // чтобы повторная отправка после проверки прошла.
                RowVersion = customer.RowVersion;
                ModelState.Remove(nameof(RowVersion));
            }

            return Page();
        }

        return RedirectToPage("./Edit", new { id });
    }
}
