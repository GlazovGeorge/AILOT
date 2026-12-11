using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

/// <summary>Снятие блокировки клиента — то же право и то же подтверждение вводом имени, что блокировка.</summary>
[ConsolePermission(ConsolePermissions.CustomersBlock)]
public class UnblockModel(ICustomerConsoleService customerConsole) : PageModel
{
    public string CustomerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    public string? BlockReason { get; private set; }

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

        if (customer.Status != CustomerStatus.Blocked)
        {
            return RedirectToPage("./Edit", new { id });
        }

        Id = id;
        CustomerName = customer.Name;
        BlockReason = customer.BlockReason;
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
        BlockReason = customer.BlockReason;

        if (!string.Equals(Confirmation, customer.Name, StringComparison.Ordinal))
        {
            Error = "Введённое имя не совпадает — разблокировка отклонена.";
            return Page();
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await customerConsole.UnblockAsync(id, RowVersion, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            if (result.Conflict)
            {
                RowVersion = customer.RowVersion;
                ModelState.Remove(nameof(RowVersion));
            }

            return Page();
        }

        return RedirectToPage("./Edit", new { id });
    }
}
