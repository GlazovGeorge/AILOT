using System.Security.Claims;
using Ailot.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Cabinet.Pilots;

/// <summary>Cabinet: pilot card of the signed-in executor. Someone else's pilot is indistinguishable from a missing one.</summary>
public sealed class DetailsModel(IPilotQueries queries) : PageModel
{
    /// <summary>The pilot, or <c>null</c> when it does not exist or belongs to another executor.</summary>
    public PilotDetails? Pilot { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        Pilot = await queries.GetAsync(userId, id, cancellationToken);
        return Pilot is null ? NotFound() : Page();
    }
}
