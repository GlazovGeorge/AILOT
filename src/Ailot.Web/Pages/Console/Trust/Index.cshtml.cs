using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Trust;

/// <summary>Owner console: pilots and confirmed cases of all executors — aggregate view.</summary>
[ConsolePermission(ConsolePermissions.ProductsView)]
public sealed class IndexModel(IPilotQueries queries) : PageModel
{
    /// <summary>All pilots of the plaza.</summary>
    public IReadOnlyList<ConsolePilotItem> Pilots { get; private set; } = [];

    /// <summary>All confirmed cases of the plaza.</summary>
    public IReadOnlyList<ConsoleCaseItem> Cases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Pilots = await queries.ListAllAsync(cancellationToken);
        Cases = await queries.ListAllCasesAsync(cancellationToken);
    }
}
