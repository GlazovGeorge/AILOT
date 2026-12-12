using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <inheritdoc cref="IConsoleDashboardService"/>
internal sealed class ConsoleDashboardService(AilotDbContext db) : IConsoleDashboardService
{
    public async Task<DashboardMetrics> GetAsync(
        DateOnly periodStart, DateOnly periodEndInclusive, CancellationToken cancellationToken)
    {
        var (currentFromUtc, currentToExclusiveUtc) = ToUtcRange(periodStart, periodEndInclusive);

        // Предыдущий период той же длины, сразу перед текущим — «7 дней» сравниваются
        // с предыдущими семью, не с случайным произвольным отрезком.
        var lengthDays = periodEndInclusive.DayNumber - periodStart.DayNumber + 1;
        var previousEnd = periodStart.AddDays(-1);
        var previousStart = previousEnd.AddDays(-(lengthDays - 1));
        var (previousFromUtc, previousToExclusiveUtc) = ToUtcRange(previousStart, previousEnd);

        var currentOrders = OrdersInRange(currentFromUtc, currentToExclusiveUtc);
        var previousOrders = OrdersInRange(previousFromUtc, previousToExclusiveUtc);

        var ordersCreated = new DashboardPeriodValue(
            await currentOrders.CountAsync(cancellationToken),
            await previousOrders.CountAsync(cancellationToken));

        // GroupBy группирует по сырому значению столбца в SQL, ещё до конвертации строки в enum;
        // если в таблице есть строки, записанные до/в обход нынешней строковой конвертации статуса
        // (например литерал порядкового номера — на практике встретилось в этой же базе), несколько
        // разных SQL-групп конвертируются в один и тот же enum, и прямой ToDictionaryAsync падает
        // на дубликате ключа. Второй, уже клиентский GroupBy по enum-значению схлопывает такие
        // случаи безопасно — сложением, не отказом.
        var currentByStatus = MergeByConvertedStatus(await currentOrders
            .GroupBy(o => o.Status)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken));
        var previousByStatus = MergeByConvertedStatus(await previousOrders
            .GroupBy(o => o.Status)
            .Select(g => new StatusCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken));
        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .Select(status => new DashboardStatusValue(
                status, currentByStatus.GetValueOrDefault(status), previousByStatus.GetValueOrDefault(status)))
            .ToList();

        var orderSum = new DashboardPeriodMoney(
            await currentOrders.SumAsync(o => o.TotalKopecks, cancellationToken),
            await previousOrders.SumAsync(o => o.TotalKopecks, cancellationToken));

        var sellerApplicationsPending = await db.Sellers.AsNoTracking()
            .CountAsync(s => s.State == SellerState.Pending, cancellationToken);
        var activeSellersCount = await db.Sellers.AsNoTracking()
            .CountAsync(s => s.State == SellerState.Active, cancellationToken);
        var publishedProductsCount = await db.Products.AsNoTracking()
            .CountAsync(p => p.IsActive && !p.HiddenByOwner, cancellationToken);
        // Клиентская база ведётся отдельно от заказов: показывает размер площадки, не оборот.
        var customersCount = await db.Customers.AsNoTracking().CountAsync(cancellationToken);

        return new DashboardMetrics(
            ordersCreated, ordersByStatus, orderSum, sellerApplicationsPending, activeSellersCount,
            publishedProductsCount, customersCount);
    }

    private IQueryable<Order> OrdersInRange(DateTime fromUtc, DateTime toExclusiveUtc) =>
        db.Orders.AsNoTracking().Where(o => o.CreatedAtUtc >= fromUtc && o.CreatedAtUtc < toExclusiveUtc);

    private static (DateTime FromUtc, DateTime ToExclusiveUtc) ToUtcRange(DateOnly start, DateOnly endInclusive) =>
        (
            DateTime.SpecifyKind(start.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
            DateTime.SpecifyKind(endInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc)
        );

    private static Dictionary<OrderStatus, int> MergeByConvertedStatus(IReadOnlyList<StatusCount> rows)
    {
        var merged = new Dictionary<OrderStatus, int>();
        foreach (var row in rows)
        {
            merged[row.Status] = merged.GetValueOrDefault(row.Status) + row.Count;
        }

        return merged;
    }

    private sealed record StatusCount(OrderStatus Status, int Count);
}
