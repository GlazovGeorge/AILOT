using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Mobile cabinets of the customer and the executor: the compact screen of the installed PWA with the
/// tasks, the pilots and the payments in the tabs.
/// </summary>
public sealed class MobileModel(AilotDbContext db) : PageModel
{
    /// <summary>Active tab: tasks, pilots or payments.</summary>
    public string Tab { get; private set; } = "tasks";

    /// <summary>Task drafts of the mobile cabinet.</summary>
    public IReadOnlyList<TaskDraft> Drafts { get; private set; } = [];

    /// <summary>Pilots of the mobile cabinet.</summary>
    public IReadOnlyList<Pilot> Pilots { get; private set; } = [];

    /// <summary>Escrows of the mobile cabinet.</summary>
    public IReadOnlyList<Escrow> Escrows { get; private set; } = [];

    /// <summary>Amount paid, kopecks.</summary>
    public long PaidKopecks { get; private set; }

    /// <summary>Amount in escrow, kopecks.</summary>
    public long HeldKopecks { get; private set; }

    public async Task OnGetAsync(string? tab, CancellationToken cancellationToken)
    {
        Tab = tab is "pilots" or "payments" ? tab : "tasks";
        Drafts = await db.TaskDrafts
            .OrderByDescending(draft => draft.CreatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);
        Pilots = await db.Pilots
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);
        Escrows = await db.Escrows
            .OrderByDescending(escrow => escrow.CreatedAtUtc)
            .Take(6)
            .ToListAsync(cancellationToken);
        PaidKopecks = Escrows.Where(escrow => escrow.Status == EscrowStatus.Paid).Sum(escrow => escrow.AmountKopecks);
        HeldKopecks = Escrows.Where(escrow => escrow.Status == EscrowStatus.Held).Sum(escrow => escrow.AmountKopecks);
    }
}
