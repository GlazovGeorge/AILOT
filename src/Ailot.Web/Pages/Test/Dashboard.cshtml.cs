using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Pilot dashboard of the customer: the KPI of the pilot, the status of its stages, the money and the
/// artifacts in one screen. The dashboard is read-only: the actions live in the pilot card and the KPI
/// screen, the dashboard shows the state to the decision maker.
/// </summary>
public sealed class DashboardModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Stage names used when the platform settings do not define them.</summary>
    public static readonly string[] DefaultStages =
    [
        "Подготовка данных",
        "Настройка решения",
        "Синтетический тест",
        "Живой трафик",
        "Замер KPI",
    ];

    /// <summary>Pilot shown on the dashboard, if any.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Escrow that holds the money of the pilot.</summary>
    public Escrow? Escrow { get; private set; }

    /// <summary>Partner installment plan of the pilot, if any.</summary>
    public InstallmentPlan? InstallmentPlan { get; private set; }

    /// <summary>Documents of the pilot deal.</summary>
    public IReadOnlyList<PilotDocument> Documents { get; private set; } = [];

    /// <summary>Cash receipts of the pilot payment.</summary>
    public IReadOnlyList<PaymentReceipt> Receipts { get; private set; } = [];

    /// <summary>Customer name as the dashboard shows it.</summary>
    public string CustomerName { get; private set; } = "ООО «Ромашка»";

    /// <summary>Executor name as the dashboard shows it.</summary>
    public string ExecutorName { get; private set; } = "Исполнитель AILOT";

    /// <summary>Stage names from the platform settings.</summary>
    public IReadOnlyList<string> StageNames { get; private set; } = DefaultStages;

    /// <summary>Stage progress in percent.</summary>
    public int StageProgressPercent => Pilot is null ? 0 : Pilot.StagesDone * 100 / Pilot.StageCount;

    /// <summary>Share of the escrow money already paid out by milestones, percent.</summary>
    public int MoneyProgressPercent => Escrow is null || Escrow.AmountKopecks == 0
        ? 0
        : (int)(Escrow.PaidMilestonesKopecks * 100 / Escrow.AmountKopecks);

    /// <summary>True when the numbered stage is already finished.</summary>
    public bool IsStageDone(int index) => Pilot is not null && index <= Pilot.StagesDone;

    /// <summary>True when the numbered stage is the one in work.</summary>
    public bool IsStageCurrent(int index) => Pilot is { Status: PilotStatus.Running } && index == Pilot.StagesDone + 1;

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        var stages = configuration.GetSection("Platform:PilotStages").GetChildren()
            .Select(section => section.Value ?? string.Empty)
            .Where(name => name.Length > 0)
            .ToList();
        StageNames = stages.Count == Pilot.StageCount ? stages : DefaultStages;

        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(p => p.Id == requested, cancellationToken)
            : await PickDefaultPilotAsync(cancellationToken);
        if (Pilot is null)
        {
            return;
        }

        Escrow = await db.Escrows
            .Include(escrow => escrow.Milestones)
            .FirstOrDefaultAsync(escrow => escrow.PilotId == Pilot.Id, cancellationToken);
        InstallmentPlan = await db.InstallmentPlans
            .Include(plan => plan.Payments)
            .Where(plan => plan.PilotId == Pilot.Id)
            .OrderByDescending(plan => plan.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        Documents = await db.PilotDocuments
            .Where(document => document.PilotId == Pilot.Id)
            .OrderByDescending(document => document.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        Receipts = await db.PaymentReceipts
            .Where(receipt => receipt.PilotId == Pilot.Id)
            .OrderByDescending(receipt => receipt.RegisteredAtUtc)
            .ToListAsync(cancellationToken);

        CustomerName = Escrow?.ClientName ?? "ООО «Ромашка»";
        ExecutorName = await db.Sellers
            .OrderBy(seller => seller.Name)
            .Select(seller => seller.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Исполнитель AILOT";
    }

    /// <summary>Pill modifier of a pilot status.</summary>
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
        PilotStatus.Failed => "KPI не достигнут",
        _ => "Черновик",
    };

    /// <summary>Label of an escrow state.</summary>
    public static string EscrowLabel(EscrowStatus status) => status switch
    {
        EscrowStatus.Held => "на удержании",
        EscrowStatus.Paid => "выплачен исполнителю",
        EscrowStatus.Refunded => "возвращён заказчику",
        EscrowStatus.Dispute => "спор",
        _ => "не оплачен",
    };

    private async Task<Pilot?> PickDefaultPilotAsync(CancellationToken cancellationToken) =>
        await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Running)
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Confirmed)
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots.OrderByDescending(pilot => pilot.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
}
