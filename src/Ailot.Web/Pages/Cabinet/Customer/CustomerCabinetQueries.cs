using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Cabinet.Customer;

/// <summary>
/// Данные кабинета заказчика, которых нет в готовых сервисах. Заказы и профиль читаются сервисами
/// (<c>IBuyerOrderService</c>, <c>IBuyerAccountService</c>) — здесь только то, для чего read-контракта
/// нет: отзывы и вопросы заказчика, а также пилоты, эскроу и документы.
///
/// Связь заказчика с пилотами и эскроу — настоящий внешний ключ <see cref="Pilot.CustomerId"/> /
/// <see cref="Escrow.CustomerId"/> (миграция AddCustomerLinksForPilotsAndEscrows): кабинет выбирает
/// строки по идентификатору клиентской записи, а не по совпадению имени. Пилот считается своим, если
/// привязан сам или если к нему привязан эскроу заказчика; документы, чеки и рассрочка берутся через
/// этого пилота. Нет привязанных записей — нет строк: выдуманных данных кабинет не показывает.
/// </summary>
public static class CustomerCabinetQueries
{
    /// <summary>Сводка по заявкам заказчика.</summary>
    public sealed record OrderSnapshot(
        int Total,
        int InProgress,
        int Completed,
        int Cancelled,
        long CompletedTurnoverKopecks,
        DateTime? LastOrderAtUtc);

    /// <summary>Свой отзыв заказчика с названием решения.</summary>
    public sealed record ReviewRow(
        int Id, string ProductName, string Text, ReviewStatus Status, DateTime CreatedAtUtc);

    /// <summary>Свой вопрос заказчика с названием решения и ответом разработчика.</summary>
    public sealed record QuestionRow(
        int Id, string ProductName, string Text, string Answer, DateTime CreatedAtUtc, DateTime? AnsweredAtUtc);

    /// <summary>Эскроу-запись заказчика: сумма, состояние, чек и план этапов.</summary>
    public sealed record EscrowRow(
        Guid Id, Guid? PilotId, string PilotTitle, long AmountKopecks, EscrowStatus Status,
        PaymentMethod PaymentMethod, DateTime CreatedAtUtc, DateTime? PaidAtUtc,
        int MilestonesTotal, int MilestonesPaid, string? ReceiptNumber, DateTime? ReceiptRegisteredAtUtc);

    /// <summary>
    /// Пилот (пилотная сделка) заказчика. Эскроу пилота может быть ещё не привязан — тогда
    /// <see cref="EscrowId"/> и <see cref="EscrowStatus"/> пусты, а суммы и этапы равны нулю.
    /// </summary>
    public sealed record PilotRow(
        Guid Id, string Title, string Kpi, PilotStatus Status, DateTime CreatedAtUtc, DateTime UpdatedAtUtc,
        int StagesDone, int StageCount, string? Baseline,
        Guid? EscrowId, EscrowStatus? EscrowStatus, long EscrowAmountKopecks,
        int MilestonesTotal, int MilestonesPaid);

    /// <summary>Этап эскроу.</summary>
    public sealed record MilestoneRow(
        int Sequence, string Title, long AmountKopecks, EscrowMilestoneStatus Status);

    /// <summary>Документ пилотной сделки.</summary>
    public sealed record DocumentRow(
        Guid Id, Guid PilotId, string PilotTitle, PilotDocumentKind Kind, string Number,
        PilotDocumentStatus Status, long AmountKopecks, int Version, DateTime CreatedAtUtc,
        DateTime? IssuedAtUtc, DateTime? SignedCustomerAtUtc, DateTime? SignedExecutorAtUtc,
        PilotDocumentEdoStatus EdoStatus);

    /// <summary>План рассрочки пилота.</summary>
    public sealed record InstallmentRow(
        string PartnerName, long TotalKopecks, int DownPaymentPercent, long DownPaymentKopecks, int Months,
        long PaidKopecks, bool IsCompleted,
        IReadOnlyList<(int Sequence, DateTime DueDate, long AmountKopecks, InstallmentPaymentStatus Status)> Payments);

    /// <summary>Чек об оплате.</summary>
    public sealed record ReceiptRow(string Number, long AmountKopecks, PaymentMethod Method, DateTime RegisteredAtUtc);

    /// <summary>Карточка пилота заказчика целиком.</summary>
    public sealed record PilotDetails(
        PilotRow Pilot,
        IReadOnlyList<MilestoneRow> Milestones,
        IReadOnlyList<DocumentRow> Documents,
        InstallmentRow? Installment,
        IReadOnlyList<ReceiptRow> Receipts,
        string? ReportTitle,
        string? ReportConclusion,
        DateTime? ReportPublishedAtUtc);

    /// <summary>Счётчики заявок заказчика по клиентской записи.</summary>
    public static async Task<OrderSnapshot> OrderSnapshotAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == customerId)
            .Select(o => new { o.Status, o.TotalKopecks, o.CreatedAtUtc })
            .ToListAsync(cancellationToken);
        if (orders.Count == 0)
        {
            return new OrderSnapshot(0, 0, 0, 0, 0, null);
        }

        return new OrderSnapshot(
            orders.Count,
            orders.Count(o => o.Status is OrderStatus.New or OrderStatus.Accepted),
            orders.Count(o => o.Status == OrderStatus.Completed),
            orders.Count(o => o.Status == OrderStatus.Cancelled),
            orders.Where(o => o.Status == OrderStatus.Completed).Sum(o => o.TotalKopecks),
            orders.Max(o => o.CreatedAtUtc));
    }

    /// <summary>Отзывы заказчика, свежие сверху.</summary>
    public static async Task<IReadOnlyList<ReviewRow>> ReviewsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken) =>
        await (from review in db.Reviews.AsNoTracking()
               join product in db.Products.AsNoTracking() on review.ProductId equals product.Id
               where review.CustomerId == customerId
               orderby review.CreatedAtUtc descending
               select new ReviewRow(review.Id, product.Name, review.Text, review.Status, review.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    /// <summary>Вопросы заказчика, свежие сверху.</summary>
    public static async Task<IReadOnlyList<QuestionRow>> QuestionsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken) =>
        await (from question in db.ProductQuestions.AsNoTracking()
               join product in db.Products.AsNoTracking() on question.ProductId equals product.Id
               where question.CustomerId == customerId
               orderby question.CreatedAtUtc descending
               select new QuestionRow(
                   question.Id, product.Name, question.Text, question.Answer,
                   question.CreatedAtUtc, question.AnsweredAtUtc))
            .ToListAsync(cancellationToken);

    /// <summary>Эскроу-записи заказчика по внешнему ключу <see cref="Escrow.CustomerId"/>.</summary>
    public static async Task<IReadOnlyList<EscrowRow>> EscrowsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken)
    {
        var escrows = await db.Escrows.AsNoTracking()
            .Include(e => e.Milestones)
            .Where(e => e.CustomerId == customerId)
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        if (escrows.Count == 0)
        {
            return [];
        }

        var escrowIds = escrows.Select(e => e.Id).ToList();
        var receipts = await db.PaymentReceipts.AsNoTracking()
            .Where(r => escrowIds.Contains(r.EscrowId))
            .ToListAsync(cancellationToken);
        var receiptByEscrow = receipts
            .GroupBy(r => r.EscrowId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.RegisteredAtUtc).First());

        var pilotIds = escrows.Where(e => e.PilotId is not null).Select(e => e.PilotId!.Value).Distinct().ToList();
        var pilotTitles = pilotIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Pilots.AsNoTracking()
                .Where(p => pilotIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Title, cancellationToken);

        return escrows.Select(escrow =>
        {
            receiptByEscrow.TryGetValue(escrow.Id, out var receipt);
            return new EscrowRow(
                escrow.Id,
                escrow.PilotId,
                escrow.PilotId is { } pilotId && pilotTitles.TryGetValue(pilotId, out var title) ? title : string.Empty,
                escrow.AmountKopecks,
                escrow.Status,
                escrow.PaymentMethod,
                escrow.CreatedAtUtc,
                escrow.PaidAtUtc,
                escrow.Milestones.Count,
                escrow.Milestones.Count(m => m.Status == EscrowMilestoneStatus.Paid),
                receipt?.Number,
                receipt?.RegisteredAtUtc);
        }).ToList();
    }

    /// <summary>
    /// Пилоты заказчика: привязанные к нему самому (<see cref="Pilot.CustomerId"/>) или через
    /// эскроу заказчика (<see cref="Escrow.CustomerId"/>). Эскроу без пилота в этот список не
    /// попадает — он виден в разделе оплат, а не как сделка.
    /// </summary>
    public static async Task<IReadOnlyList<PilotRow>> PilotsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken)
    {
        var pilotIds = await OwnPilotIdsAsync(db, customerId, cancellationToken);
        if (pilotIds.Count == 0)
        {
            return [];
        }

        var pilots = await db.Pilots.AsNoTracking()
            .Where(p => pilotIds.Contains(p.Id))
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        // Один пилот может иметь несколько эскроу — для карточки списка берём свежайший из своих.
        var escrows = await db.Escrows.AsNoTracking()
            .Include(e => e.Milestones)
            .Where(e => e.CustomerId == customerId && e.PilotId != null && pilotIds.Contains(e.PilotId!.Value))
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var escrowsByPilot = escrows
            .GroupBy(e => e.PilotId!.Value)
            .ToDictionary(g => g.Key, g => g.First());

        return pilots.Select(pilot =>
        {
            escrowsByPilot.TryGetValue(pilot.Id, out var escrow);
            return new PilotRow(
                pilot.Id,
                pilot.Title,
                pilot.Kpi,
                pilot.Status,
                pilot.CreatedAtUtc,
                pilot.UpdatedAtUtc,
                pilot.StagesDone,
                Pilot.StageCount,
                pilot.Baseline,
                escrow?.Id,
                escrow?.Status,
                escrow?.AmountKopecks ?? 0,
                escrow?.Milestones.Count ?? 0,
                escrow?.Milestones.Count(m => m.Status == EscrowMilestoneStatus.Paid) ?? 0);
        }).ToList();
    }

    /// <summary>Документы пилотных сделок заказчика — по его пилотам.</summary>
    public static async Task<IReadOnlyList<DocumentRow>> DocumentsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken)
    {
        var pilotIds = await OwnPilotIdsAsync(db, customerId, cancellationToken);
        if (pilotIds.Count == 0)
        {
            return [];
        }

        var pilots = await db.Pilots.AsNoTracking()
            .Where(p => pilotIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Title, cancellationToken);
        var documents = await db.PilotDocuments.AsNoTracking()
            .Where(d => pilotIds.Contains(d.PilotId))
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return documents.Select(document => ToRow(document, pilots)).ToList();
    }

    /// <summary>
    /// Карточка пилота только если он принадлежит этому заказчику (привязан сам или через эскроу
    /// заказчика). Чужой пилот неотличим от несуществующего — <c>null</c>, как у остальных карточек.
    /// </summary>
    public static async Task<PilotDetails?> PilotDetailsAsync(
        AilotDbContext db, int customerId, Guid pilotId, CancellationToken cancellationToken)
    {
        var ownedPilotIds = await OwnPilotIdsAsync(db, customerId, cancellationToken, pilotId);
        if (!ownedPilotIds.Contains(pilotId))
        {
            return null;
        }

        var pilot = await db.Pilots.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pilotId, cancellationToken);
        if (pilot is null)
        {
            return null;
        }

        var escrow = await db.Escrows.AsNoTracking()
            .Include(e => e.Milestones)
            .Where(e => e.CustomerId == customerId && e.PilotId == pilotId)
            .OrderByDescending(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var pilotRow = new PilotRow(
            pilot.Id,
            pilot.Title,
            pilot.Kpi,
            pilot.Status,
            pilot.CreatedAtUtc,
            pilot.UpdatedAtUtc,
            pilot.StagesDone,
            Pilot.StageCount,
            pilot.Baseline,
            escrow?.Id,
            escrow?.Status,
            escrow?.AmountKopecks ?? 0,
            escrow?.Milestones.Count ?? 0,
            escrow?.Milestones.Count(m => m.Status == EscrowMilestoneStatus.Paid) ?? 0);

        var pilotTitles = new Dictionary<Guid, string> { [pilot.Id] = pilot.Title };
        var documents = await db.PilotDocuments.AsNoTracking()
            .Where(d => d.PilotId == pilotId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var plan = await db.InstallmentPlans.AsNoTracking()
            .Include(p => p.Payments)
            .Where(p => p.PilotId == pilotId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var installment = plan is null
            ? null
            : new InstallmentRow(
                plan.PartnerName,
                plan.TotalKopecks,
                plan.DownPaymentPercent,
                plan.DownPaymentKopecks,
                plan.Months,
                plan.PaidKopecks,
                plan.IsCompleted,
                plan.Payments
                    .OrderBy(payment => payment.Sequence)
                    .Select(payment => (payment.Sequence, payment.DueDate, payment.AmountKopecks, payment.Status))
                    .ToList());

        var receipts = escrow is null
            ? []
            : await db.PaymentReceipts.AsNoTracking()
                .Where(r => r.EscrowId == escrow.Id)
                .OrderByDescending(r => r.RegisteredAtUtc)
                .Select(r => new ReceiptRow(r.Number, r.AmountKopecks, r.Method, r.RegisteredAtUtc))
                .ToListAsync(cancellationToken);

        var report = await db.PilotReports.AsNoTracking()
            .Where(r => r.PilotId == pilotId)
            .OrderByDescending(r => r.PublishedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        return new PilotDetails(
            pilotRow,
            escrow is null
                ? []
                : escrow.Milestones
                    .OrderBy(m => m.Sequence)
                    .Select(m => new MilestoneRow(m.Sequence, m.Title, m.AmountKopecks, m.Status))
                    .ToList(),
            documents.Select(document => ToRow(document, pilotTitles)).ToList(),
            installment,
            receipts,
            report?.Title,
            report?.Conclusion,
            report?.PublishedAtUtc);
    }

    /// <summary>
    /// Пилоты заказчика по внешнему ключу: сам пилот привязан к клиентской записи или к записи
    /// привязан эскроу этого пилота. <paramref name="onlyPilotId"/> сужает выборку для карточки —
    /// принадлежность чужого пилота так проверяется тем же запросом, что и список.
    /// </summary>
    private static async Task<IReadOnlyList<Guid>> OwnPilotIdsAsync(
        AilotDbContext db, int customerId, CancellationToken cancellationToken, Guid? onlyPilotId = null)
    {
        var byPilot = db.Pilots.AsNoTracking()
            .Where(p => p.CustomerId == customerId)
            .Select(p => p.Id);
        var byEscrow = db.Escrows.AsNoTracking()
            .Where(e => e.CustomerId == customerId && e.PilotId != null)
            .Select(e => e.PilotId!.Value);
        var query = byPilot.Union(byEscrow);
        if (onlyPilotId is { } pilotId)
        {
            query = query.Where(id => id == pilotId);
        }

        return await query.ToListAsync(cancellationToken);
    }

    private static DocumentRow ToRow(PilotDocument document, IReadOnlyDictionary<Guid, string> pilotTitles)
    {
        pilotTitles.TryGetValue(document.PilotId, out var title);
        return new DocumentRow(
            document.Id,
            document.PilotId,
            title ?? string.Empty,
            document.Kind,
            document.Number,
            document.Status,
            document.AmountKopecks,
            document.Version,
            document.CreatedAtUtc,
            document.IssuedAtUtc,
            document.SignedCustomerAtUtc,
            document.SignedExecutorAtUtc,
            document.EdoStatus);
    }

    /// <summary>Название вида документа для экрана.</summary>
    public static string KindName(PilotDocumentKind kind) => kind switch
    {
        PilotDocumentKind.Invoice => "Счёт",
        PilotDocumentKind.Act => "Акт",
        PilotDocumentKind.Contract => "Договор пилота",
        PilotDocumentKind.Nda => "Соглашение о конфиденциальности",
        _ => kind.ToString(),
    };

    /// <summary>Название состояния документа для экрана.</summary>
    public static string DocumentStatusName(PilotDocumentStatus status) => status switch
    {
        PilotDocumentStatus.Draft => "Черновик",
        PilotDocumentStatus.Issued => "Выставлен",
        PilotDocumentStatus.Signed => "Подписан обеими сторонами",
        _ => status.ToString(),
    };

    /// <summary>Название состояния пилота для экрана.</summary>
    public static string PilotStatusName(PilotStatus status) => status switch
    {
        PilotStatus.Draft => "Черновик",
        PilotStatus.Running => "Пилот идёт",
        PilotStatus.Confirmed => "Результат подтверждён",
        PilotStatus.Failed => "Пилот не достиг KPI",
        _ => status.ToString(),
    };

    /// <summary>Название состояния эскроу для экрана; <c>null</c> — эскроу к пилоту не привязан.</summary>
    public static string EscrowStatusName(EscrowStatus? status) => status switch
    {
        null => "эскроу не привязан",
        EscrowStatus.None => "Создан, деньги не получены",
        EscrowStatus.Held => "Деньги удерживаются платформой",
        EscrowStatus.Paid => "Выплачено исполнителю",
        EscrowStatus.Refunded => "Возвращено заказчику",
        EscrowStatus.Dispute => "Спор: деньги удерживаются до решения",
        _ => status.Value.ToString(),
    };

    /// <summary>Название способа оплаты для экрана.</summary>
    public static string PaymentMethodName(PaymentMethod method) => method switch
    {
        PaymentMethod.Invoice => "по счёту",
        PaymentMethod.Sbp => "СБП",
        PaymentMethod.Card => "картой",
        _ => method.ToString(),
    };

    /// <summary>Название состояния этапа эскроу для экрана.</summary>
    public static string MilestoneStatusName(EscrowMilestoneStatus status) => status switch
    {
        EscrowMilestoneStatus.Pending => "ожидает",
        EscrowMilestoneStatus.Unlocked => "открыт к выплате",
        EscrowMilestoneStatus.Paid => "выплачен",
        _ => status.ToString(),
    };
}
