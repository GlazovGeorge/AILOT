using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Employees;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class IndexModel(IConsoleEmployeeAdminService employeeAdmin) : PageModel
{
    public IReadOnlyList<ConsoleEmployeeItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await employeeAdmin.ListAsync(cancellationToken);
    }
}
