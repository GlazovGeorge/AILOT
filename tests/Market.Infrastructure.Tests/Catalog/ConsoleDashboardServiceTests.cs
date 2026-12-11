using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Catalog;

public class ConsoleDashboardServiceTests : InfrastructureTestBase
{
    // Прогон делит `market2_test` с остальными тестами, которые тоже сеют заказы «сейчас» —
    // сравнение «сегодня, было/стало» гонится с ними за общий счётчик и время от времени ловит
    // чужую параллельную вставку (xUnit по умолчанию гоняет тестовые классы параллельно).
    // Уникальный случайный день в прошлом, которым не пользуется ни один другой тест в проекте
    // (проверено: ни один файл не бэкдейтит CreatedAtUtc), даёт точный, а не приблизительный счёт.
    [Fact]
    public async Task GetAsync_OrdersOnASpecificHistoricalDay_CountsExactlySeededOrders()
    {
        var day = RandomHistoricalDay();
        var (_, firstOrderId) = await SeedOrderAsync(10000);
        var (_, secondOrderId) = await SeedOrderAsync(25000);
        await BackdateOrderAsync(firstOrderId, day);
        await BackdateOrderAsync(secondOrderId, day);

        var metrics = await GetMetricsAsync(day, day);

        Assert.Equal(2, metrics.OrdersCreated.Current);
        Assert.Equal(35000, metrics.OrderSum.CurrentKopecks);
    }

    [Fact]
    public async Task GetAsync_OrderOutsideRequestedPeriod_IsExcludedFromCurrent()
    {
        var day = RandomHistoricalDay();
        var otherDay = day.AddDays(5);
        var (_, orderId) = await SeedOrderAsync(5000);
        await BackdateOrderAsync(orderId, otherDay);

        var metrics = await GetMetricsAsync(day, day);

        Assert.Equal(0, metrics.OrdersCreated.Current);
    }

    [Fact]
    public async Task GetAsync_PreviousPeriod_CoversTheDayRightBeforeCurrentStart()
    {
        var day = RandomHistoricalDay();
        var (_, orderId) = await SeedOrderAsync(7000);
        await BackdateOrderAsync(orderId, day.AddDays(-1));

        // Период — сам «day» (длина 1 день); предыдущий период той же длины — день ровно перед ним.
        var metrics = await GetMetricsAsync(day, day);

        Assert.Equal(1, metrics.OrdersCreated.Previous);
    }

    [Fact]
    public async Task GetAsync_RawStatusValueDistinctFromEnumName_MergesIntoTheSameStatusInsteadOfThrowing()
    {
        // Живая база несёт как минимум одну строку с "Status" = "0" — записана до/в обход
        // нынешней строковой конвертации статуса (Enum.Parse принимает и порядковый номер как
        // строку). SQL группирует "New" и "0" как разные значения столбца; оба переводятся
        // в один и тот же OrderStatus.New — без клиентского слияния это раньше падало
        // ArgumentException «duplicate key» на ToDictionaryAsync (поймано живым прогоном, не тестом).
        var day = RandomHistoricalDay();
        var (_, namedStatusOrderId) = await SeedOrderAsync(1000);
        var (_, rawStatusOrderId) = await SeedOrderAsync(2000);
        await BackdateOrderAsync(namedStatusOrderId, day);
        await BackdateOrderAsync(rawStatusOrderId, day);

        await using (var db = TestDbContextFactory.Create())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE \"Orders\" SET \"Status\" = '0' WHERE \"Id\" = {rawStatusOrderId}");
        }

        var exception = await Record.ExceptionAsync(() => GetMetricsAsync(day, day));
        Assert.Null(exception);

        var metrics = await GetMetricsAsync(day, day);
        var newStatusCount = metrics.OrdersByStatus.Single(s => s.Status == OrderStatus.New).Current;
        Assert.Equal(2, newStatusCount);
    }

    [Fact]
    public async Task GetAsync_StatusBreakdown_CountsOrderUnderItsOwnStatus()
    {
        var day = RandomHistoricalDay();
        var (_, orderId) = await SeedOrderAsync(1000);
        await BackdateOrderAsync(orderId, day);

        var metrics = await GetMetricsAsync(day, day);

        var newStatusCount = metrics.OrdersByStatus.Single(s => s.Status == OrderStatus.New).Current;
        Assert.Equal(1, newStatusCount);
        Assert.All(
            metrics.OrdersByStatus.Where(s => s.Status != OrderStatus.New),
            s => Assert.Equal(0, s.Current));
    }

    // Не привязан к периоду (текущее состояние площадки целиком) — точная дельта здесь
    // действительно гонится с параллельными тестами; направление изменения проверяем, не число.
    [Fact]
    public async Task GetAsync_ActiveSellersAndPublishedProducts_IncreaseAfterSeeding()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var before = await GetMetricsAsync(today, today);

        await using var setup = TestDbContextFactory.Create();
        var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("dashboard-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("dashboard-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-D",
            "Кратко", "<p>Полно</p>", 1000, 1);
        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.Add(product);
        await setup.SaveChangesAsync(CancellationToken.None);

        var after = await GetMetricsAsync(today, today);

        Assert.True(after.ActiveSellersCount > before.ActiveSellersCount);
        Assert.True(after.PublishedProductsCount > before.PublishedProductsCount);
    }

    private static DateOnly RandomHistoricalDay() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-Random.Shared.Next(100, 3000)));

    private static async Task<DashboardMetrics> GetMetricsAsync(DateOnly start, DateOnly endInclusive)
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleDashboardService(db);
        return await service.GetAsync(start, endInclusive, CancellationToken.None);
    }

    private static async Task BackdateOrderAsync(int orderId, DateOnly day)
    {
        await using var db = TestDbContextFactory.Create();
        var backdated = DateTime.SpecifyKind(day.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Orders\" SET \"CreatedAtUtc\" = {backdated} WHERE \"Id\" = {orderId}");
    }

    private static async Task<(int SellerId, int OrderId)> SeedOrderAsync(long totalKopecks)
    {
        await using var setup = TestDbContextFactory.Create();

        var seller = new Seller(
            Slug.Create("dashboard-order-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        setup.Sellers.Add(seller);
        await setup.SaveChangesAsync(CancellationToken.None);

        var order = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), DateTime.UtcNow);
        order.AddLine(null, null, "Товар", string.Empty, "SKU", totalKopecks, 1);
        setup.Orders.Add(order);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (seller.Id, order.Id);
    }
}
