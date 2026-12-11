using System.Security.Claims;
using Ailot.Application;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Cases;

/// <summary>Cabinet: confirmed cases of the signed-in executor, read from the database.</summary>
public sealed class IndexModel(IPilotQueries queries) : PageModel
{
    /// <summary>Confirmed cases of the executor, freshest first.</summary>
    public IReadOnlyList<CaseListItem> Cases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        Cases = await queries.ListCasesAsync(userId, cancellationToken);
    }
}
