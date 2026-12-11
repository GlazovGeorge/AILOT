using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

[ConsolePermission(ConsolePermissions.CustomersEdit)]
public class NewModel(ICustomerConsoleService customerConsole) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var result = await customerConsole.CreateAsync(
            Input.Name, Input.Email, Input.Phone, Input.Comment, Input.ConsentBasis, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? Phone { get; set; }

        public string? Comment { get; set; }

        public string? ConsentBasis { get; set; }
    }
}
