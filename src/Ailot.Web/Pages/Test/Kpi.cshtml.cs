using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>KPI confirmation: the newest pilot with two-sided signatures.</summary>
public sealed class KpiModel(AilotDbContext db) : PageModel
{
    /// <summary>The newest pilot, or <c>null</c> when none exists.</summary>
    public Pilot? Pilot { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        // The actionable pilot first: the one waiting for signatures is what the screen is for.
        Pilot = await db.Pilots
            .Where(p => p.Status == PilotStatus.Running)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>The customer signs the KPI result.</summary>
    public async Task<IActionResult> OnPostCustomerAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.ConfirmByCustomer(DateTime.UtcNow);
            await CompleteAsync(pilot, cancellationToken);
        }

        return RedirectToPage("/Test/Kpi");
    }

    /// <summary>The executor signs the KPI result.</summary>
    public async Task<IActionResult> OnPostExecutorAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.ConfirmByExecutor(DateTime.UtcNow);
            await CompleteAsync(pilot, cancellationToken);
        }

        return RedirectToPage("/Test/Kpi");
    }

    /// <summary>KPI not reached: the pilot fails and the held escrow goes back to the customer.</summary>
    public async Task<IActionResult> OnPostFailAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.Fail(DateTime.UtcNow);
            var escrow = await db.Escrows.FirstOrDefaultAsync(
                e => e.PilotId == id && e.Status == EscrowStatus.Held, cancellationToken);
            escrow?.Refund(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Kpi");
    }

    /// <summary>
    /// Once both sides signed, the confirmed case is written into the executor's profile exactly once:
    /// the reputation of the platform is built from confirmed results, never from reviews.
    /// </summary>
    private async Task CompleteAsync(Pilot pilot, CancellationToken cancellationToken)
    {
        if (pilot.Status == PilotStatus.Confirmed)
        {
            var exists = await db.ConfirmedCases.AnyAsync(
                c => c.ExecutorUserId == pilot.ExecutorUserId && c.Title == pilot.Title,
                cancellationToken);
            if (!exists)
            {
                db.ConfirmedCases.Add(new ConfirmedCase(
                    pilot.Title, pilot.Kpi, "по пилоту", pilot.ExecutorUserId, DateTime.UtcNow));
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
