using System.Globalization;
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

    /// <summary>Forecast of the pilot success with the factors behind it.</summary>
    public PilotForecast.Forecast? Forecast { get; private set; }

    /// <summary>Agreed answer SLA in hours, a platform setting.</summary>
    public int SlaAnswerHours { get; private set; }

    /// <summary>Agreed pilot SLA in days, a platform setting.</summary>
    public int SlaPilotDays { get; private set; }

    /// <summary>Agreed payout SLA in days, a platform setting.</summary>
    public int SlaPayoutDays { get; private set; }

    /// <summary>Warranty window after the confirmed pilot, a platform setting.</summary>
    public int WarrantyDays { get; private set; }

    /// <summary>Synthetic datasets available for the demo.</summary>
    public IReadOnlyList<SyntheticDataset> Datasets { get; private set; } = [];

    /// <summary>Number of rows in a synthetic dataset, a platform setting.</summary>
    public int SyntheticDatasetRows { get; private set; } = 40;

    /// <summary>Synthetic dataset chosen for the pilot, if any.</summary>
    public SyntheticDataset? ChosenDataset => SyntheticDatasets.Find(Pilot?.SyntheticDatasetCode);

    /// <summary>Chooses the synthetic dataset for the demo of a draft pilot.</summary>
    public async Task<IActionResult> OnPostChooseDatasetAsync(Guid id, string datasetCode, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Draft && SyntheticDatasets.Find(datasetCode) is not null)
        {
            pilot.ChooseSyntheticDataset(datasetCode, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot", new { pilotId = id });
    }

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

    /// <summary>Cash receipts of the pilot payment.</summary>
    public IReadOnlyList<PaymentReceipt> Receipts { get; private set; } = [];

    /// <summary>Partner installment plan of the pilot, if any.</summary>
    public InstallmentPlan? InstallmentPlan { get; private set; }

    /// <summary>Installment partner, a platform setting.</summary>
    public string InstallmentPartner { get; private set; } = "Демо-Банк";

    /// <summary>Default installment term in months, a platform setting.</summary>
    public int InstallmentMonths { get; private set; } = 6;

    /// <summary>Default down payment share, a platform setting.</summary>
    public int InstallmentDownPaymentPercent { get; private set; } = 30;

    /// <summary>
    /// Creates the partner installment plan: the partner pays the pilot to the platform, the customer
    /// repays the schedule. The partner is simulated, the schedule is the real object of the card.
    /// </summary>
    public async Task<IActionResult> OnPostCreateInstallmentAsync(Guid id, int months, int downPercent, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is null)
        {
            return RedirectToPage();
        }

        var partner = configuration.GetValue("Platform:Payments:InstallmentPartner", "Демо-Банк");
        var planMonths = months is >= 1 and <= InstallmentPlan.MaxMonths
            ? months
            : configuration.GetValue("Platform:Payments:InstallmentMonths", 6);
        var planDownPercent = downPercent is >= 0 and <= 90
            ? downPercent
            : configuration.GetValue("Platform:Payments:InstallmentDownPaymentPercent", 30);
        var now = DateTime.UtcNow;

        if (pilot.Status == PilotStatus.Draft)
        {
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == id, cancellationToken);
            if (escrow is null)
            {
                escrow = new Escrow(id, "ООО «Ромашка»", 120_000_00, now);
                await AttachCustomerAsync(escrow, pilot, cancellationToken);
                db.Escrows.Add(escrow);
            }

            escrow.Hold(now, PaymentMethod.Invoice);
            if (!escrow.HasMilestones)
            {
                var created = escrow.PlanMilestones(EscrowMilestoneSettings.Read(configuration));
                db.EscrowMilestones.AddRange(created);
            }

            var plan = new InstallmentPlan(id, escrow.AmountKopecks, planDownPercent, planMonths, partner, now);
            db.InstallmentPlans.Add(plan);

            var receiptSequence = await db.PaymentReceipts.CountAsync(cancellationToken) + 1;
            var receiptPrefix = configuration.GetValue("Platform:Payments:ReceiptPrefix", "AILOT");
            db.PaymentReceipts.Add(new PaymentReceipt(
                escrow.Id,
                id,
                escrow.AmountKopecks,
                PaymentMethod.Invoice,
                PaymentReceiptNumbering.Format(receiptPrefix, now.Year, receiptSequence),
                DemoFiscalData.For(receiptSequence),
                now));

            pilot.Start(now);
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (pilot.Status == PilotStatus.Running)
        {
            var exists = await db.InstallmentPlans.AnyAsync(p => p.PilotId == id, cancellationToken);
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == id, cancellationToken);
            if (!exists && escrow is { Status: EscrowStatus.Held })
            {
                db.InstallmentPlans.Add(new InstallmentPlan(id, escrow.AmountKopecks, planDownPercent, planMonths, partner, now));
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return RedirectToPage();
    }

    /// <summary>Marks the next scheduled installment payment as paid.</summary>
    public async Task<IActionResult> OnPostPayInstallmentAsync(Guid id, CancellationToken cancellationToken)
    {
        var plan = await db.InstallmentPlans
            .Include(p => p.Payments)
            .Where(p => p.PilotId == id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (plan is not null && !plan.IsCompleted)
        {
            plan.PayNext(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>Name of the executor shown in the documents.</summary>
    public string ExecutorName { get; private set; } = "Исполнитель AILOT";

    /// <summary>Contract templates of the platform: the pilot contract and the NDA.</summary>
    public IReadOnlyList<ContractTemplate> ContractTemplates { get; private set; } = [];

    /// <summary>Default term of a contract in days, a platform setting.</summary>
    public int ContractDefaultDays { get; private set; } = 30;

    /// <summary>Template of a contract document: code, title, kind and the body with deal placeholders.</summary>
    public sealed record ContractTemplate(string Code, string Title, PilotDocumentKind Kind, string Body);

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
        var now = DateTime.UtcNow;
        var document = new PilotDocument(
            id,
            documentKind,
            await NextDocumentNumberAsync(documentKind, cancellationToken),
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
        var executorName = await LoadExecutorNameAsync(cancellationToken);
        var html = PilotDocumentHtml.Render(
            document,
            pilot,
            escrow,
            escrow?.ClientName ?? "ООО «Ромашка»",
            executorName,
            configuration.GetValue("Platform:Documents:OperatorName", "AILOT"),
            configuration.GetValue("Platform:Documents:OperatorInn", string.Empty),
            configuration.GetValue("Platform:Documents:EdoProviderName", "Демо-ЭДО"),
            DateTime.UtcNow);

        return File(Encoding.UTF8.GetBytes(html), "text/html; charset=utf-8", PilotDocumentHtml.FileName(document));
    }

    /// <summary>Builds the pilot contract or the NDA from a platform template and the deal fields.</summary>
    public async Task<IActionResult> OnPostCreateContractAsync(Guid id, string templateCode, int days, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        var template = LoadContractTemplates().FirstOrDefault(t => t.Code == templateCode);
        if (pilot is null || template is null)
        {
            return RedirectToPage();
        }

        var termDays = days > 0 ? days : LoadContractDefaultDays();
        var escrow = await LoadEscrowAsync(id, cancellationToken);
        var executorName = await LoadExecutorNameAsync(cancellationToken);
        var content = template.Body
            .Replace("{executor}", executorName)
            .Replace("{pilot}", pilot.Title)
            .Replace("{customer}", escrow?.ClientName ?? "ООО «Ромашка»")
            .Replace("{kpi}", pilot.Kpi)
            .Replace("{amount}", ((escrow?.AmountKopecks ?? 120_000_00) / 100).ToString("N0", CultureInfo.GetCultureInfo("ru-RU")))
            .Replace("{days}", termDays.ToString(CultureInfo.InvariantCulture));

        var now = DateTime.UtcNow;
        var document = new PilotDocument(
            id,
            template.Kind,
            await NextDocumentNumberAsync(template.Kind, cancellationToken),
            escrow?.AmountKopecks ?? 120_000_00,
            now);
        document.Fill(content, now);
        document.Issue(now);
        db.PilotDocuments.Add(document);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage();
    }

    /// <summary>Creates the next version of a contract: the previous version stays in the history.</summary>
    public async Task<IActionResult> OnPostNewContractVersionAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await db.PilotDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null || document.Kind is not (PilotDocumentKind.Contract or PilotDocumentKind.Nda))
        {
            return RedirectToPage();
        }

        var now = DateTime.UtcNow;
        var next = document.NewVersion(now);
        next.Issue(now);
        db.PilotDocuments.Add(next);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage();
    }

    /// <summary>Sends the signed document to the electronic exchange (ЭДО); no real provider is connected.</summary>
    public async Task<IActionResult> OnPostSendToEdoAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await db.PilotDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null || document.Status == PilotDocumentStatus.Draft
            || document.EdoStatus != PilotDocumentEdoStatus.None
            || (document.SignedCustomerAtUtc is null && document.SignedExecutorAtUtc is null))
        {
            return RedirectToPage();
        }

        document.SendToEdo(DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
    }

    /// <summary>
    /// The document comes back from the electronic exchange signed: the missing side is signed with the
    /// exchange certificate. The provider is simulated, the platform does not talk to a real ЭДО yet.
    /// </summary>
    public async Task<IActionResult> OnPostConfirmEdoAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await db.PilotDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null || document.EdoStatus != PilotDocumentEdoStatus.Sent)
        {
            return RedirectToPage();
        }

        var now = DateTime.UtcNow;
        if (document.SignedCustomerAtUtc is null)
        {
            document.SignByCustomer(now, $"AILOT-EDO-CUST-{now:yyyyMMddHHmmss}");
        }

        if (document.SignedExecutorAtUtc is null)
        {
            document.SignByExecutor(now, $"AILOT-EDO-EXEC-{now:yyyyMMddHHmmss}");
        }

        document.ConfirmEdo(now);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
    }

    /// <summary>Signs the issued document for one side; the certificate marks the signature in the document.</summary>
    public async Task<IActionResult> OnPostSignDocumentAsync(Guid documentId, string side, CancellationToken cancellationToken)
    {
        var document = await db.PilotDocuments.FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);
        if (document is null || document.Status == PilotDocumentStatus.Draft)
        {
            return RedirectToPage();
        }

        var isCustomer = string.Equals(side, "customer", StringComparison.OrdinalIgnoreCase);
        var isExecutor = string.Equals(side, "executor", StringComparison.OrdinalIgnoreCase);
        if (!isCustomer && !isExecutor)
        {
            return RedirectToPage();
        }

        var now = DateTime.UtcNow;
        var certificate = $"AILOT-{(isCustomer ? "CUST" : "EXEC")}-{now:yyyyMMddHHmmss}";
        if (isCustomer)
        {
            document.SignByCustomer(now, certificate);
        }
        else
        {
            document.SignByExecutor(now, certificate);
        }

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage();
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

    /// <summary>
    /// Привязывает эскроу к клиентской записи, если заказчик с таким именем уже есть в клиентской
    /// базе, и того же заказчика — пилоту (у пилота нет своего снимка имени). Нет совпадения —
    /// обе строки остаются со снимком, оформление не падает.
    /// </summary>
    private async Task AttachCustomerAsync(Escrow escrow, Pilot pilot, CancellationToken cancellationToken)
    {
        var customer = await CustomerLinks.AttachToCustomerByNameAsync(db, escrow, cancellationToken);
        if (customer is not null && pilot.CustomerId is null)
        {
            pilot.AttachCustomer(customer);
        }
    }

    /// <summary>The actionable pilot first: the running one, then a draft (payment), then the newest.</summary>
    private async Task<Pilot?> PickDefaultPilotAsync(CancellationToken cancellationToken) =>
        await db.Pilots
            .Where(p => p.Status == PilotStatus.Running)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots
            .Where(p => p.Status == PilotStatus.Draft)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);

    private async Task<string> LoadExecutorNameAsync(CancellationToken cancellationToken) =>
        await db.Sellers
            .OrderBy(s => s.Name)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "Исполнитель AILOT";

    private async Task<string> NextDocumentNumberAsync(PilotDocumentKind kind, CancellationToken cancellationToken)
    {
        var prefix = configuration.GetValue("Platform:Documents:NumberPrefix", "AILOT");
        var now = DateTime.UtcNow;
        var sequence = await db.PilotDocuments
            .CountAsync(d => d.Kind == kind && d.CreatedAtUtc.Year == now.Year, cancellationToken) + 1;
        return PilotDocumentNumbering.Format(prefix, kind, now.Year, sequence);
    }

    private IReadOnlyList<ContractTemplate> LoadContractTemplates() =>
        configuration.GetSection("Platform:ContractTemplates").GetChildren()
            .Select(s => new ContractTemplate(
                s["Code"] ?? string.Empty,
                s["Title"] ?? string.Empty,
                Enum.TryParse<PilotDocumentKind>(s["Kind"], ignoreCase: true, out var kind)
                    ? kind
                    : PilotDocumentKind.Contract,
                s["Body"] ?? string.Empty))
            .Where(t => t.Code.Length > 0 && t.Title.Length > 0 && t.Body.Length > 0)
            .ToList();

    private int LoadContractDefaultDays() =>
        configuration.GetValue("Platform:Documents:ContractDefaultDays", 30);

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

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        SlaAnswerHours = configuration.GetValue("Platform:SlaAnswerHours", 24);
        SlaPilotDays = configuration.GetValue("Platform:SlaPilotDays", 21);
        SlaPayoutDays = configuration.GetValue("Platform:SlaPayoutDays", 3);
        WarrantyDays = configuration.GetValue("Platform:WarrantyDays", 30);
        Datasets = SyntheticDatasets.All;
        SyntheticDatasetRows = configuration.GetValue("Platform:SyntheticDatasetRows", 40);
        KpiTemplates = configuration.GetSection("KpiTemplates").GetChildren()
            .Select(s => (s["Metric"] ?? string.Empty, s["Threshold"] ?? string.Empty))
            .Where(s => s.Item1.Length > 0)
            .ToList();

        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(p => p.Id == requested, cancellationToken)
            : await PickDefaultPilotAsync(cancellationToken);

        if (Pilot is not null)
        {
            var history = await db.Pilots
                .Where(p => p.ExecutorUserId == Pilot.ExecutorUserId)
                .Select(p => p.Status)
                .ToListAsync(cancellationToken);
            var verified = await db.Sellers
                .AnyAsync(s => s.UserId == Pilot.ExecutorUserId && s.VerifiedAtUtc != null, cancellationToken);
            Forecast = PilotForecast.Estimate(new PilotForecast.Input(
                Pilot.Baseline is not null,
                Pilot.KpiThresholdValue is not null,
                Pilot.StagesDone,
                Pilot.StageCount,
                history.Count(status => status == PilotStatus.Confirmed),
                history.Count(status => status == PilotStatus.Failed),
                verified));
        }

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
            Receipts = await db.PaymentReceipts
                .Where(receipt => receipt.PilotId == Pilot.Id)
                .OrderByDescending(receipt => receipt.RegisteredAtUtc)
                .ToListAsync(cancellationToken);
            InstallmentPlan = await db.InstallmentPlans
                .Include(plan => plan.Payments)
                .Where(plan => plan.PilotId == Pilot.Id)
                .OrderByDescending(plan => plan.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);
            InstallmentPartner = configuration.GetValue("Platform:Payments:InstallmentPartner", "Демо-Банк");
            InstallmentMonths = configuration.GetValue("Platform:Payments:InstallmentMonths", 6);
            InstallmentDownPaymentPercent = configuration.GetValue("Platform:Payments:InstallmentDownPaymentPercent", 30);
            ExecutorName = await LoadExecutorNameAsync(cancellationToken);
            ContractTemplates = LoadContractTemplates();
            ContractDefaultDays = LoadContractDefaultDays();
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

    /// <summary>Running → confirmed: both sides have confirmed the KPI result; the warranty starts.</summary>
    public async Task<IActionResult> OnPostConfirmAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.Confirm(DateTime.UtcNow);
            var warrantyDays = configuration.GetValue("Platform:WarrantyDays", 30);
            if (warrantyDays > 0 && pilot.WarrantyEndsAtUtc is null)
            {
                pilot.StartWarranty(warrantyDays, DateTime.UtcNow);
            }

            await PilotReportPublisher.PublishAsync(db, pilot, DateTime.UtcNow, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pilot");
    }

    /// <summary>The customer claims the warranty: the executor has to bring the result to the agreed KPI.</summary>
    public async Task<IActionResult> OnPostClaimWarrantyAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.WarrantyEndsAtUtc is not null && pilot.WarrantyClaimedAtUtc is null
            && pilot.WarrantyEndsAtUtc > DateTime.UtcNow)
        {
            pilot.ClaimWarranty(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage();
    }

    /// <summary>
    /// The customer pays for the pilot: the platform is the merchant (decision D-007), the money is
    /// received by the platform and held in escrow until both sides confirm the KPI. The pilot starts
    /// after the payment. No real provider is connected in the prototype: the payment is simulated and
    /// the cash receipt carries demo fiscal data.
    /// </summary>
    public async Task<IActionResult> OnPostPayAsync(Guid id, string? method, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Draft)
        {
            var paymentMethod = Enum.TryParse<PaymentMethod>(method, ignoreCase: true, out var parsed)
                ? parsed
                : PaymentMethod.Invoice;
            var now = DateTime.UtcNow;
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == id, cancellationToken);
            if (escrow is null)
            {
                escrow = new Escrow(id, "ООО «Ромашка»", 120_000_00, now);
                await AttachCustomerAsync(escrow, pilot, cancellationToken);
                db.Escrows.Add(escrow);
            }

            escrow.Hold(now, paymentMethod);
            if (!escrow.HasMilestones)
            {
                var created = escrow.PlanMilestones(EscrowMilestoneSettings.Read(configuration));
                db.EscrowMilestones.AddRange(created);
            }

            pilot.Start(now);

            var receiptSequence = await db.PaymentReceipts.CountAsync(cancellationToken) + 1;
            var receiptPrefix = configuration.GetValue("Platform:Payments:ReceiptPrefix", "AILOT");
            db.PaymentReceipts.Add(new PaymentReceipt(
                escrow.Id,
                id,
                escrow.AmountKopecks,
                paymentMethod,
                PaymentReceiptNumbering.Format(receiptPrefix, now.Year, receiptSequence),
                DemoFiscalData.For(receiptSequence),
                now));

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
