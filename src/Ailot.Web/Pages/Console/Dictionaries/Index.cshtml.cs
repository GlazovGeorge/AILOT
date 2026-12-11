using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Dictionaries;

[ConsolePermission(ConsolePermissions.DictionariesEdit)]
public class IndexModel(IDictionaryAdminService dictionaryAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<DictionarySummary> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.DictionariesEdit, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Rows = await dictionaryAdmin.ListAsync(cancellationToken);
    }
}
