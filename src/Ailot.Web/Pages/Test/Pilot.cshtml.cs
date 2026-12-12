using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Pilot card: the newest pilot from the database with its real status transitions.</summary>
public sealed class PilotModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>The newest pilot, or <c>null</c> when none exists yet.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Agreed answer SLA in hours, a platform setting.</summary>
    public int SlaAnswerHours { get; private set; }

    /// <summary>Agreed pilot SLA in days, a platform setting.</summary>
    public int SlaPilotDays { get; private set; }

    /// <summary>Agreed payout SLA in days, a platform setting.</summary>
    public int SlaPayoutDays { get; private set; }

    /// <summary>True when the running pilot is older than the agreed SLA.</summary>
    public bool IsOverdue { get; private set; }

    /// <summary>KPI templates of the platform: ready metrics with thresholds, a settings list.</summary>
    public IReadOnlyList<(string Metric, string Threshold)> KpiTemplates { get; private set; } = [];

    /// <summary>Baseline entered by the customer.</summary>
    [BindProperty]
    public string BaselineInput { get; set; } = string.Empty;

    /// <summary>Platform commission percent, a platform setting.</summary>
    public int CommissionPercent { get; private set; }

    /// <summary>Pilot amount in kopecks, from the escrow record.</summary>
    public long PilotAmountKopecks { get; private set; }

    /// <summary>Commission in kopecks.</summary>
    public long CommissionKopecks { get; private set; }

    /// <summary>Amount the executor receives after the commission.</summary>
    public long PayoutKopecks { get; private set; }

    /// <summary>Records the baseline measurement of the pilot.</summary>
    public async Task<IActionResult> OnPostBaselineAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && !string.IsNullOrWhiteSpace(BaselineInput))
        {
            pilot.SetBaseline(BaselineInput);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        SlaAnswerHours = configuration.GetValue("Platform:SlaAnswerHours", 24);
        SlaPilotDays = configuration.GetValue("Platform:SlaPilotDays", 21);
        SlaPayoutDays = configuration.GetValue("Platform:SlaPayoutDays", 3);
        KpiTemplates = configuration.GetSection("KpiTemplates").GetChildren()
            .Select(s => (s["Metric"] ?? string.Empty, s["Threshold"] ?? string.Empty))
            .Where(s => s.Item1.Length > 0)
            .ToList();

        // The actionable pilot first: the running one (stage controls), then a draft (payment), then the newest.
        Pilot = await db.Pilots
            .Where(p => p.Status == PilotStatus.Running)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await db.Pilots
                .Where(p => p.Status == PilotStatus.Draft)
                .OrderByDescending(p => p.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken)
            ?? await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);

        IsOverdue = Pilot is not null
            && Pilot.Status == PilotStatus.Running
            && (DateTime.UtcNow - Pilot.CreatedAtUtc).TotalDays > SlaPilotDays;

        CommissionPercent = configuration.GetValue("Platform:CommissionPercent", 3);
        if (Pilot is not null)
        {
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == Pilot.Id, cancellationToken);
            PilotAmountKopecks = escrow?.AmountKopecks ?? 12_000_000;
            CommissionKopecks = PilotAmountKopecks * CommissionPercent / 100;
            PayoutKopecks = PilotAmountKopecks - CommissionKopecks;
        }
    }

    /// <summary>Draft → running: the customer has paid and the pilot starts.</summary>
    public async Task<IActionResult> OnPostStartAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Draft)
        {
            pilot.Start(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    /// <summary>Running → confirmed: both sides have confirmed the KPI result.</summary>
    public async Task<IActionResult> OnPostConfirmAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.Confirm(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    /// <summary>
    /// The customer pays for the pilot: the platform is the merchant (decision D-007), the money is
    /// received by the platform and held in escrow until both sides confirm the KPI. The pilot starts
    /// after the payment. No real provider is connected in the prototype: the payment is simulated.
    /// </summary>
    public async Task<IActionResult> OnPostPayAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Draft)
        {
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == id, cancellationToken);
            if (escrow is null)
            {
                escrow = new Escrow(id, "ООО «Ромашка»", 120_000_00, DateTime.UtcNow);
                db.Escrows.Add(escrow);
            }

            escrow.Hold(DateTime.UtcNow);
            pilot.Start(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    /// <summary>Marks the next stage of the running pilot as finished.</summary>
    public async Task<IActionResult> OnPostStageAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running && pilot.StagesDone < Pilot.StageCount)
        {
            pilot.AdvanceStage(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    /// <summary>Pill modifier for a pilot status.</summary>
    public static string StatusCss(PilotStatus status) => status switch
    {
        PilotStatus.Confirmed => "sys-st-ok",
        PilotStatus.Running => "sys-st-run",
        _ => "sys-st-gray",
    };

    /// <summary>Human label of a pilot status.</summary>
    public static string StatusLabel(PilotStatus status) => status switch
    {
        PilotStatus.Confirmed => "Результат подтверждён",
        PilotStatus.Running => "Пилот идёт",
        _ => "Черновик",
    };
}
