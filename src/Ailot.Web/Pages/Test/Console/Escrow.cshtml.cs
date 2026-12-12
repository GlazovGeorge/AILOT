using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test.Console;

/// <summary>Escrow register: every payment with its state and dates, read from the database.</summary>
public sealed class EscrowModel(AilotDbContext db) : PageModel
{
    /// <summary>Escrow records, newest first.</summary>
    public IReadOnlyList<Escrow> Escrows { get; private set; } = [];

    /// <summary>Money currently held by the platform, kopecks.</summary>
    public long HeldSum { get; private set; }

    /// <summary>Money paid to executors net of commission, kopecks.</summary>
    public long PaidSum { get; private set; }

    /// <summary>Money returned to customers, kopecks.</summary>
    public long RefundedSum { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Escrows = await db.Escrows.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(cancellationToken);
        HeldSum = Escrows.Where(e => e.Status == EscrowStatus.Held).Sum(e => e.AmountKopecks);
        PaidSum = Escrows.Where(e => e.Status == EscrowStatus.Paid).Sum(e => e.AmountKopecks - e.CommissionKopecks);
        RefundedSum = Escrows.Where(e => e.Status == EscrowStatus.Refunded).Sum(e => e.AmountKopecks);
    }

    /// <summary>Operator verdict on a disputed escrow: pay the executor or return the money.</summary>
    public async Task<IActionResult> OnPostVerdictAsync(Guid id, string verdict, CancellationToken cancellationToken)
    {
        var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (escrow is not null && escrow.Status == EscrowStatus.Dispute)
        {
            var now = DateTime.UtcNow;
            if (verdict == "pay")
            {
                escrow.Pay(escrow.AmountKopecks / 100 * 3, now);
            }
            else
            {
                escrow.Refund(now);
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Console/Escrow");
    }

    /// <summary>Pill modifier for an escrow state.</summary>
    public static string StatusCss(EscrowStatus status) => status switch
    {
        EscrowStatus.Held => "sys-st-amber",
        EscrowStatus.Paid => "sys-st-ok",
        EscrowStatus.Refunded => "sys-st-blue",
        EscrowStatus.Dispute => "sys-st-warn",
        _ => "sys-st-gray",
    };

    /// <summary>Human label of an escrow state.</summary>
    public static string StatusLabel(EscrowStatus status) => status switch
    {
        EscrowStatus.Held => "На удержании",
        EscrowStatus.Paid => "Выплачена",
        EscrowStatus.Refunded => "Возвращена",
        EscrowStatus.Dispute => "Спор",
        _ => "Не внесена",
    };
}
