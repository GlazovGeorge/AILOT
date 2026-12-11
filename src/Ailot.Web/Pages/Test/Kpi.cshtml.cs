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
        Pilot = await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>The customer signs the KPI result.</summary>
    public async Task<IActionResult> OnPostCustomerAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.ConfirmByCustomer(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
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
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Kpi");
    }
}
