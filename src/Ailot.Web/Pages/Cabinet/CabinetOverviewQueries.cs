using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Cabinet;

/// <summary>
/// Числа обзора кабинета разработчика, которых нет в готовых сервисах: оборот и счётчики по всем
/// решениям продавца, суммы эскроу его пилотов. Запросы идут напрямую к контексту, как на страницах
/// консоли: кабинет не кэшируется, объём выборок здесь мал, а отдельный read-сервис ради одного
/// экрана не заводится. Все выборки ограничены учётной записью снаружи — sellerId ищется по UserId.
/// </summary>
public static class CabinetOverviewQueries
{
    /// <summary>Сводка по данным продавца; <c>null</c>, если учётная запись не привязана к продавцу.</summary>
    public sealed record DeveloperSummary(
        int OrdersTotal,
        int OrdersCompleted,
        long CompletedTurnoverKopecks,
        int ReviewsTotal,
        int QuestionsTotal,
        int QuestionsUnanswered,
        int PilotsTotal,
        int PilotsRunning,
        int CasesTotal,
        long EscrowHeldKopecks,
        long EscrowPaidKopecks,
        long EscrowRefundedKopecks,
        long EscrowDisputeKopecks);

    /// <summary>
    /// Сводка продавца по учётной записи. Эскроу связан с исполнителем через пилота
    /// (<see cref="Pilot.ExecutorUserId"/>), а не с продавцом напрямую — суммы берутся из этих пилотов.
    /// </summary>
    public static async Task<DeveloperSummary?> LoadAsync(
        AilotDbContext db, string userId, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == userId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        var id = sellerId.Value;

        var ordersTotal = await db.Orders.CountAsync(o => o.SellerId == id, cancellationToken);
        var ordersCompleted = await db.Orders.CountAsync(
            o => o.SellerId == id && o.Status == OrderStatus.Completed, cancellationToken);
        var completedTurnover = await db.Orders
            .Where(o => o.SellerId == id && o.Status == OrderStatus.Completed)
            .SumAsync(o => (long?)o.TotalKopecks, cancellationToken) ?? 0;

        var productIds = db.Products.Where(p => p.SellerId == id).Select(p => p.Id);
        var reviewsTotal = await db.Reviews.CountAsync(r => productIds.Contains(r.ProductId), cancellationToken);
        var questionsTotal = await db.ProductQuestions
            .CountAsync(q => productIds.Contains(q.ProductId), cancellationToken);
        var questionsUnanswered = await db.ProductQuestions
            .CountAsync(q => productIds.Contains(q.ProductId) && q.AnsweredAtUtc == null, cancellationToken);

        var pilotsTotal = await db.Pilots.CountAsync(p => p.ExecutorUserId == userId, cancellationToken);
        var pilotsRunning = await db.Pilots
            .CountAsync(p => p.ExecutorUserId == userId && p.Status == PilotStatus.Running, cancellationToken);
        var casesTotal = await db.ConfirmedCases
            .CountAsync(c => c.ExecutorUserId == userId, cancellationToken);

        var escrows = await db.Escrows.AsNoTracking()
            .Where(e => e.PilotId != null
                && db.Pilots.Any(p => p.Id == e.PilotId && p.ExecutorUserId == userId))
            .Select(e => new { e.Status, e.AmountKopecks })
            .ToListAsync(cancellationToken);
        long SumOf(EscrowStatus status) => escrows
            .Where(e => e.Status == status)
            .Sum(e => e.AmountKopecks);

        return new DeveloperSummary(
            ordersTotal,
            ordersCompleted,
            completedTurnover,
            reviewsTotal,
            questionsTotal,
            questionsUnanswered,
            pilotsTotal,
            pilotsRunning,
            casesTotal,
            SumOf(EscrowStatus.Held),
            SumOf(EscrowStatus.Paid),
            SumOf(EscrowStatus.Refunded),
            SumOf(EscrowStatus.Dispute));
    }
}
