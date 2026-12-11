using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Roles;

[ConsolePermission(ConsolePermissions.TeamManage)]
public class IndexModel(IConsoleRoleAdminService roleAdmin) : PageModel
{
    public IReadOnlyList<ConsoleRoleAdminItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await roleAdmin.ListAsync(cancellationToken);
    }
}
