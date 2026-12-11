using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Roles;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class DeleteModel(IConsoleRoleAdminService roleAdmin) : PageModel
{
    public string RoleName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var role = await roleAdmin.GetAsync(id, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        Id = id;
        RoleName = role.Name;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var role = await roleAdmin.GetAsync(id, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        Id = id;
        RoleName = role.Name;

        if (!string.Equals(Confirmation, role.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — удаление отклонено.";
            return Page();
        }

        var result = await roleAdmin.DeleteAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("./Index");
    }
}
