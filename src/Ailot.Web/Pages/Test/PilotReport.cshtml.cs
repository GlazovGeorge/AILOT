using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Printable post-pilot report: baseline, KPI, verdict, conclusion and both signatures. When the pilot
/// is confirmed the report is published automatically into the executor's profile and into the case.
/// </summary>
public sealed class PilotReportModel(AilotDbContext db) : PageModel
{
    /// <summary>Pilot of the report, or <c>null</c> when none exists.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Escrow record of the pilot, when paid.</summary>
    public Escrow? Escrow { get; private set; }

    /// <summary>Published report of the pilot, if the pilot is confirmed.</summary>
    public PilotReport? Report { get; private set; }

    /// <summary>Confirmed case the report was published into, if any.</summary>
    public ConfirmedCase? ConfirmedCase { get; private set; }

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(pilot => pilot.Id == requested, cancellationToken)
            : await db.Pilots
                  .Where(pilot => pilot.Status == PilotStatus.Confirmed)
                  .OrderByDescending(pilot => pilot.CreatedAtUtc)
                  .FirstOrDefaultAsync(cancellationToken)
              ?? await db.Pilots.OrderByDescending(pilot => pilot.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
        if (Pilot is null)
        {
            return;
        }

        Escrow = await db.Escrows.FirstOrDefaultAsync(escrow => escrow.PilotId == Pilot.Id, cancellationToken);
        Report = await db.PilotReports.FirstOrDefaultAsync(report => report.PilotId == Pilot.Id, cancellationToken);
        if (Report?.ConfirmedCaseId is { } caseId)
        {
            ConfirmedCase = await db.ConfirmedCases.FirstOrDefaultAsync(item => item.Id == caseId, cancellationToken);
        }
    }
}
