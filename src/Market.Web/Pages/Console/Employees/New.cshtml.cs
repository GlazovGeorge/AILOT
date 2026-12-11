using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Employees;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class NewModel(IConsoleEmployeeAdminService employeeAdmin, IConsoleRoleAdminService roleAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<ConsoleRoleAdminItem> Roles { get; private set; } = [];

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public string? CreatedEmail { get; private set; }

    public string? TemporaryPassword { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Roles = await roleAdmin.ListAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Roles = await roleAdmin.ListAsync(cancellationToken);

        var result = await employeeAdmin.CreateAsync(Input.Email, Input.ConsoleRoleId, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        // Остаёмся на странице — временный пароль виден один раз и нигде не хранится
        // в открытом виде, редирект его бы потерял.
        CreatedEmail = Input.Email;
        TemporaryPassword = result.TemporaryPassword;
        return Page();
    }

    public sealed class InputModel
    {
        public string Email { get; set; } = string.Empty;

        public int ConsoleRoleId { get; set; }
    }
}
