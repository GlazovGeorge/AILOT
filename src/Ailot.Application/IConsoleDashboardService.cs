using Ailot.Domain;

namespace Ailot.Application;

/// <summary>
/// Показатели площадки за период для дашборда консоли. Прямые запросы к БД, без кэша (консоль
/// вне output cache) — свежие числа на каждый заход. Реализация — в <c>Ailot.Infrastructure</c>.
/// </summary>
public interface IConsoleDashboardService
{
    /// <summary>
    /// Показатели за <paramref name="periodStart"/>…<paramref name="periodEndInclusive"/> (обе
    /// границы включительно) вместе со сравнением за предыдущий период той же длины, и текущим
    /// состоянием площадки (без периода — заявки, активные продавцы, опубликованные товары).
    /// </summary>
    Task<DashboardMetrics> GetAsync(
        DateOnly periodStart, DateOnly periodEndInclusive, CancellationToken cancellationToken);
}

/// <summary>Число за текущий период вместе с тем же числом за предыдущий период той же длины.</summary>
public sealed record DashboardPeriodValue(int Current, int Previous);

/// <summary>Сумма в копейках за текущий и предыдущий период.</summary>
public sealed record DashboardPeriodMoney(long CurrentKopecks, long PreviousKopecks);

/// <summary>Число заказов одного статуса за текущий и предыдущий период.</summary>
public sealed record DashboardStatusValue(OrderStatus Status, int Current, int Previous);

/// <summary>Показатели дашборда консоли.</summary>
public sealed record DashboardMetrics(
    DashboardPeriodValue OrdersCreated,
    IReadOnlyList<DashboardStatusValue> OrdersByStatus,
    DashboardPeriodMoney OrderSum,
    int SellerApplicationsPending,
    int ActiveSellersCount,
    int PublishedProductsCount,
    int CustomersCount);
