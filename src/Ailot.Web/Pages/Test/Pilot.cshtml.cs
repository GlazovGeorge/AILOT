using System.Text;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Ailot.Web.Formatting;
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

    /// <summary>Escrow that holds the money of the pilot, if it exists.</summary>
    public Escrow? Escrow { get; private set; }

    /// <summary>Milestone plan from the platform settings: titles and percentage shares.</summary>
    public IReadOnlyList<(string Title, int Percent)> MilestonePlan { get; private set; } = [];

    /// <summary>Amount paid out by milestones, in kopecks.</summary>
    public long MilestonesPaidKopecks => Escrow?.PaidMilestonesKopecks ?? 0;

    /// <summary>Share of the escrow already paid out by milestones, percent.</summary>
    public int MilestonesProgressPercent => Escrow is null || Escrow.AmountKopecks == 0
        ? 0
        : (int)(MilestonesPaidKopecks * 100 / Escrow.AmountKopecks);

    /// <summary>Sequence number of the first pending milestone, or zero when there is none.</summary>
    public int NextPendingSequence => Escrow?.Milestones
        .FirstOrDefault(m => m.Status == EscrowMilestoneStatus.Pending)?.Sequence ?? 0;

    /// <summary>Documents of the pilot deal.</summary>
    public IReadOnlyList<PilotDocument> Documents { get; private set; } = [];

    /// <summary>Name of the executor shown in the documents.</summary>
    public string ExecutorName { get; private set; } = "Исполнитель AILOT";

    /// <summary>Issues the invoice or the act of the pilot: the document is assembled from the deal data.</summary>
    public async Task<IActionResult> OnPostIssueDocumentAsync(Guid id, string kind, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is null || !Enum.TryParse<PilotDocumentKind>(kind, ignoreCase: true, out var documentKind)
            || documentKind is not (PilotDocumentKind.Invoice or PilotDocumentKind.Act))
        {
            return RedirectToPage();
        }

        if (await db.PilotDocuments.AnyAsync(d => d.PilotId == id && d.Kind == documentKind, cancellationToken))
        {
            return RedirectToPage();
        }

        var escrow = await LoadEscrowAsync(id, cancellationToken);
        var amount = escrow?.AmountKopecks ?? 120_000_00;
        var prefix = configuration.GetValue("Platform:Documents:NumberPrefix", "AILOT");
        var now = DateTime.UtcNow;
        var sequence = await db.PilotDocuments
            .CountAsync(d => d.Kind == documentKind && d.CreatedAtUtc.Year == now.Year, cancellationToken) + 1;
        var document = new PilotDocument(
            id,
            documentKind,
            PilotDocumentNumbering.Format(prefix, documentKind, now.Year, sequence),
            amount,
            now);
        document.Issue(now);
        db.PilotDocuments.Add(document);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage();
    }

    /// <summary>Downloads the document: a printable HTML page that the browser saves as PDF.</summary>
    public async Task<IActionResult> OnGetDownloadAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await db.PilotDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == document.PilotId, cancellationToken);
        if (pilot is null)
        {
            return NotFound();
        }

        var escrow = await LoadEscrowAsync(pilot.Id, cancellationToken);
        var executorName = await db.Sellers
            .OrderBy(s => s.Name)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Исполнитель AILOT";
        var html = PilotDocumentHtml.Render(
            document,
            pilot,
            escrow,
            escrow?.ClientName ?? "ООО «Ромашка»",
            executorName,
            configuration.GetValue("Platform:Documents:OperatorName", "AILOT"),
            configuration.GetValue("Platform:Documents:OperatorInn", string.Empty),
            DateTime.UtcNow);

        return File(Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", PilotDocumentHtml.FileName(document));
    }

    /// <summary>Splits the held money of the pilot into milestones from the platform settings.</summary>
    public async Task<IActionResult> OnPostPlanMilestonesAsync(Guid id, CancellationToken cancellationToken)
    {
        var escrow = await LoadEscrowAsync(id, cancellationToken);
        if (escrow is { Status: EscrowStatus.Held } && !escrow.HasMilestones)
        {
            var created = escrow.PlanMilestones(EscrowMilestoneSettings.Read(configuration));
            db.EscrowMilestones.AddRange(created);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Unlocks the next milestone: its money can be paid separately.</summary>
    public async Task<IActionResult> OnPostUnlockMilestoneAsync(Guid id, CancellationToken cancellationToken)
    {
        var escrow = await LoadEscrowAsync(id, cancellationToken);
        if (escrow is { Status: EscrowStatus.Held }
            && escrow.Milestones.Any(m => m.Status == EscrowMilestoneStatus.Pending))
        {
            escrow.UnlockNextMilestone(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Pays the next unlocked milestone separately; the last one closes the escrow.</summary>
    public async Task<IActionResult> OnPostPayMilestoneAsync(Guid id, CancellationToken cancellationToken)
    {
        var escrow = await LoadEscrowAsync(id, cancellationToken);
        if (escrow is { Status: EscrowStatus.Held }
            && escrow.Milestones.Any(m => m.Status == EscrowMilestoneStatus.Unlocked))
        {
            var commissionPercent = configuration.GetValue("Platform:CommissionPercent", 3);
            escrow.PayNextMilestone(escrow.AmountKopecks * commissionPercent / 100, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    private async Task<Escrow?> LoadEscrowAsync(Guid pilotId, CancellationToken cancellationToken) =>
        await db.Escrows
            .Include(e => e.Milestones)
            .FirstOrDefaultAsync(e => e.PilotId == pilotId, cancellationToken);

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
        MilestonePlan = EscrowMilestoneSettings.Read(configuration);
        if (Pilot is not null)
        {
            Escrow = await LoadEscrowAsync(Pilot.Id, cancellationToken);
            PilotAmountKopecks = Escrow?.AmountKopecks ?? 12_000_000;
            CommissionKopecks = PilotAmountKopecks * CommissionPercent / 100;
            PayoutKopecks = PilotAmountKopecks - CommissionKopecks;
            Documents = await db.PilotDocuments
                .Where(d => d.PilotId == Pilot.Id)
                .OrderByDescending(d => d.CreatedAtUtc)
                .ToListAsync(cancellationToken);
            ExecutorName = await db.Sellers
                .OrderBy(s => s.Name)
                .Select(s => s.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? "Исполнитель AILOT";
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
            if (!escrow.HasMilestones)
            {
                var created = escrow.PlanMilestones(EscrowMilestoneSettings.Read(configuration));
                db.EscrowMilestones.AddRange(created);
            }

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
