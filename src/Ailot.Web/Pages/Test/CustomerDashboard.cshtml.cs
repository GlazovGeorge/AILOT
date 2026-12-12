using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Customer dashboard: all the deals, the pilots, the payments and the documents of the customer in one
/// place, with the ROI estimate of the cabinet.
/// </summary>
public sealed class CustomerDashboardModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Task drafts of the customer cabinet.</summary>
    public int DraftCount { get; private set; }

    /// <summary>All pilots of the demo customer.</summary>
    public IReadOnlyList<Pilot> Pilots { get; private set; } = [];

    /// <summary>All escrows of the demo customer.</summary>
    public IReadOnlyList<Escrow> Escrows { get; private set; } = [];

    /// <summary>Number of the confirmed cases.</summary>
    public int ConfirmedCases { get; private set; }

    /// <summary>Amount paid for the pilots, kopecks.</summary>
    public long PaidKopecks { get; private set; }

    /// <summary>Amount still held in escrow, kopecks.</summary>
    public long HeldKopecks { get; private set; }

    /// <summary>Amount refunded to the customer, kopecks.</summary>
    public long RefundedKopecks { get; private set; }

    /// <summary>ROI estimate of the cabinet.</summary>
    public RoiCalculator.Result? Roi { get; private set; }

    /// <summary>Effect percent of the ROI estimate, a platform setting.</summary>
    public int EffectPercent { get; private set; }

    /// <summary>Label of the escrow status.</summary>
    public static string StatusLabel(EscrowStatus status) => status switch
    {
        EscrowStatus.Paid => "оплачено",
        EscrowStatus.Refunded => "возвращено",
        EscrowStatus.Dispute => "спор",
        EscrowStatus.Held => "в эскроу",
        _ => "создан",
    };

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        DraftCount = await db.TaskDrafts.CountAsync(cancellationToken);
        Pilots = await db.Pilots
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        Escrows = await db.Escrows
            .OrderByDescending(escrow => escrow.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        ConfirmedCases = await db.ConfirmedCases.CountAsync(cancellationToken);
        PaidKopecks = Escrows.Where(escrow => escrow.Status == EscrowStatus.Paid).Sum(escrow => escrow.AmountKopecks);
        HeldKopecks = Escrows.Where(escrow => escrow.Status == EscrowStatus.Held).Sum(escrow => escrow.AmountKopecks);
        RefundedKopecks = Escrows.Where(escrow => escrow.Status == EscrowStatus.Refunded).Sum(escrow => escrow.AmountKopecks);
        EffectPercent = configuration.GetValue("Platform:Roi:EffectPercent", 20);
        Roi = RoiCalculator.Estimate(PaidKopecks, EffectPercent);
    }
}
