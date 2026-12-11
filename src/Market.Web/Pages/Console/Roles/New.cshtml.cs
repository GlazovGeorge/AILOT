using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Roles;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class NewModel(IConsoleRoleAdminService roleAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var result = await roleAdmin.CreateAsync(Input.Name, Input.PermissionKeys ?? [], cancellationToken);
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

        public List<string>? PermissionKeys { get; set; }
    }
}
