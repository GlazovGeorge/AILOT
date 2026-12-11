using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Pages;

[ConsolePermission(ConsolePermissions.PagesEdit)]
public class IndexModel(IInfoPageAdminService infoPageAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<InfoPageAdminItem> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.PagesEdit, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Rows = await infoPageAdmin.ListAsync(cancellationToken);
    }
}
