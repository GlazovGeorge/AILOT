using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Employees;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class IndexModel(IConsoleEmployeeAdminService employeeAdmin) : PageModel
{
    public IReadOnlyList<ConsoleEmployeeItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await employeeAdmin.ListAsync(cancellationToken);
    }
}
