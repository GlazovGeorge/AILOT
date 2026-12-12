using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Public library of confirmed cases: reputation built from facts, not reviews.</summary>
public sealed class CasesModel(AilotDbContext db) : PageModel
{
    /// <summary>Confirmed cases, newest first.</summary>
    public IReadOnlyList<ConfirmedCase> Cases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Cases = await db.ConfirmedCases.OrderByDescending(c => c.CreatedAtUtc).Take(20).ToListAsync(cancellationToken);
}
