using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Roles;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class EditModel(IConsoleRoleAdminService roleAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string RoleName { get; private set; } = string.Empty;

    public bool IsProtected { get; private set; }

    public IReadOnlySet<string> CheckedKeys { get; private set; } = new HashSet<string>();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var role = await roleAdmin.GetAsync(id, cancellationToken);
        if (role is null)
        {
            return NotFound();
        }

        ApplyDetails(role);
        Input = new InputModel { Id = role.Id, Name = role.Name, RowVersion = role.RowVersion };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var result = await roleAdmin.UpdateAsync(
            Input.Id, Input.Name, Input.PermissionKeys ?? [], Input.RowVersion, cancellationToken);

        if (!result.Succeeded)
        {
            Errors = result.Errors;
            IsConflict = result.Conflict;
            RoleName = Input.Name;
            CheckedKeys = (Input.PermissionKeys ?? []).ToHashSet();

            var current = await roleAdmin.GetAsync(Input.Id, cancellationToken);
            if (current is not null)
            {
                IsProtected = current.IsProtected;
                if (result.Conflict)
                {
                    Input.RowVersion = current.RowVersion;
                    ModelState.Remove("Input.RowVersion");
                }
            }

            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = Input.Id });
    }

    private void ApplyDetails(ConsoleRoleAdminDetails role)
    {
        RoleName = role.Name;
        IsProtected = role.IsProtected;
        CheckedKeys = role.PermissionKeys.ToHashSet();
    }

    public sealed class InputModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public List<string>? PermissionKeys { get; set; }

        public uint RowVersion { get; set; }
    }
}
