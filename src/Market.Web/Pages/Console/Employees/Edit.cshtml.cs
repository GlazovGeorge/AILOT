using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Employees;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class EditModel(IConsoleEmployeeAdminService employeeAdmin, IConsoleRoleAdminService roleAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string Email { get; private set; } = string.Empty;

    public ConsoleEmployeeStatus Status { get; private set; }

    public IReadOnlyList<ConsoleRoleAdminItem> Roles { get; private set; } = [];

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string id, CancellationToken cancellationToken)
    {
        var employee = await employeeAdmin.GetAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        Roles = await roleAdmin.ListAsync(cancellationToken);
        ApplyDetails(employee);
        Input = new InputModel { UserId = employee.UserId, ConsoleRoleId = employee.ConsoleRoleId ?? 0 };
        return Page();
    }

    public async Task<IActionResult> OnPostChangeRoleAsync(CancellationToken cancellationToken)
    {
        var result = await employeeAdmin.ChangeRoleAsync(Input.UserId, Input.ConsoleRoleId, cancellationToken);
        return await ReloadAfterAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostBlockAsync(CancellationToken cancellationToken)
    {
        var result = await employeeAdmin.BlockAsync(Input.UserId, CurrentUserId, cancellationToken);
        return await ReloadAfterAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostUnblockAsync(CancellationToken cancellationToken)
    {
        var result = await employeeAdmin.UnblockAsync(Input.UserId, cancellationToken);
        return await ReloadAfterAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken)
    {
        var result = await employeeAdmin.DeactivateAsync(Input.UserId, CurrentUserId, cancellationToken);
        return await ReloadAfterAsync(result, cancellationToken);
    }

    private async Task<IActionResult> ReloadAfterAsync(
        ConsoleEmployeeOperationResult result, CancellationToken cancellationToken)
    {
        if (result.Outcome == ConsoleEmployeeOperationOutcome.NotFound)
        {
            return NotFound();
        }

        var employee = await employeeAdmin.GetAsync(Input.UserId, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        Roles = await roleAdmin.ListAsync(cancellationToken);
        ApplyDetails(employee);

        if (!result.Succeeded)
        {
            Errors = result.Errors;
            Input.ConsoleRoleId = employee.ConsoleRoleId ?? 0;
            return Page();
        }

        return RedirectToPage("./Edit", new { id = Input.UserId });
    }

    private void ApplyDetails(ConsoleEmployeeDetails employee)
    {
        Email = employee.Email;
        Status = employee.Status;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class InputModel
    {
        public string UserId { get; set; } = string.Empty;

        public int ConsoleRoleId { get; set; }
    }
}
