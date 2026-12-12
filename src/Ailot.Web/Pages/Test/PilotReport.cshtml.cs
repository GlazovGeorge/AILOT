using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Printable pilot report: baseline, KPI, verdict and signatures — the document for management.</summary>
public sealed class PilotReportModel(AilotDbContext db) : PageModel
{
    /// <summary>The newest pilot, or <c>null</c> when none exists.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Escrow record of the pilot, when paid.</summary>
    public Escrow? Escrow { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Pilot = await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
        if (Pilot is not null)
        {
            Escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == Pilot.Id, cancellationToken);
        }
    }
}
