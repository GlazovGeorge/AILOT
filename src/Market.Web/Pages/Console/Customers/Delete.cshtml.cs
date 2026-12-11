using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

[ConsolePermission(ConsolePermissions.CustomersDelete)]
public class DeleteModel(ICustomerConsoleService customerConsole) : PageModel
{
    public string CustomerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await customerConsole.GetAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        Id = id;
        CustomerName = customer.Name;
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

        if (!string.Equals(Confirmation, customer.Name, StringComparison.Ordinal))
        {
            Error = "Введённое имя не совпадает — удаление отклонено.";
            return Page();
        }

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await customerConsole.DeleteAsync(id, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
