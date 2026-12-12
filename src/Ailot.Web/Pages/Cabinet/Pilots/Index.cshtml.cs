using System.Security.Claims;
using Ailot.Application;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Pilots;

/// <summary>Cabinet: pilots of the signed-in executor, read from the database.</summary>
public sealed class IndexModel(IPilotQueries queries) : PageModel
{
    /// <summary>Pilots of the executor, freshest first.</summary>
    public IReadOnlyList<PilotListItem> Pilots { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        Pilots = await queries.ListAsync(userId, cancellationToken);
    }
}
