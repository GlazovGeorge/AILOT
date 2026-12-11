using System.Text;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Jobs;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Jobs;

public class ReportJobHandlerTests : InfrastructureTestBase
{
    private readonly string _filesRoot =
        Path.Combine(Path.GetTempPath(), "market2-report-tests-" + Guid.NewGuid().ToString("N"));

    private static readonly Func<int, CancellationToken, Task> NoOpProgress = (_, _) => Task.CompletedTask;

    [Fact]
    public async Task SellerSummary_CountsOrdersByStatusWithinPeriodOnly()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var (sellerId, otherSellerId) = await SeedSellersAsync(suffix);

        var inPeriodNew = await SeedOrderAsync(sellerId, new DateOnly(2026, 6, 10), 10000);
        var inPeriodAccepted = await SeedOrderAsync(sellerId, new DateOnly(2026, 6, 15), 20000);
        await ChangeStatusAsync(inPeriodAccepted, OrderStatus.Accepted);
        var outOfPeriod = await SeedOrderAsync(sellerId, new DateOnly(2026, 7, 1), 99999);
        var otherSeller = await SeedOrderAsync(otherSellerId, new DateOnly(2026, 6, 12), 5000);
        _ = (inPeriodNew, outOfPeriod, otherSeller);

        await using var db = TestDbContextFactory.Create();
        var handler = new SellerSummaryReportJobHandler(db, Options.Create(new JobFilesOptions { FilesRoot = _filesRoot }));
        var parameters = new ReportJobParameters(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), null);
        var context = new BackgroundJobRunContext(1, System.Text.Json.JsonSerializer.Serialize(parameters), "owner-1");

        var fileName = await handler.RunAsync(context, NoOpProgress, CancellationToken.None);

        Assert.NotNull(fileName);
        var csv = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(_filesRoot, fileName!)));
        Assert.Contains("Продавец;Заказов всего;Сумма;Новых;Принято;Выполнено;Отменено", csv);
        Assert.Contains("2;300.00;1;1;0;0", csv); // сводка по нашему продавцу: 2 заказа, 300 руб, 1 новый, 1 принят
        Assert.DoesNotContain("99999", csv);
    }

    [Fact]
    public async Task CompletedOrders_ListsOnlyCompletedWithoutBuyerPii()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var (sellerId, _) = await SeedSellersAsync(suffix);

        var completed = await SeedOrderAsync(sellerId, new DateOnly(2026, 6, 10), 15000);
        await ChangeStatusAsync(completed, OrderStatus.Accepted);
        await ChangeStatusAsync(completed, OrderStatus.Completed);
        var stillNew = await SeedOrderAsync(sellerId, new DateOnly(2026, 6, 11), 30000);
        _ = stillNew;

        await using var db = TestDbContextFactory.Create();
        var handler = new CompletedOrdersReportJobHandler(db, Options.Create(new JobFilesOptions { FilesRoot = _filesRoot }));
        var parameters = new ReportJobParameters(new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 30), null);
        var context = new BackgroundJobRunContext(2, System.Text.Json.JsonSerializer.Serialize(parameters), "owner-1");

        var fileName = await handler.RunAsync(context, NoOpProgress, CancellationToken.None);

        Assert.NotNull(fileName);
        var csv = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(_filesRoot, fileName!)));
        Assert.Contains("Номер;Дата;Продавец;Сумма", csv);
        Assert.Contains("150.00", csv);
        Assert.DoesNotContain("300.00", csv); // заказ в статусе New не входит в отчёт
        Assert.DoesNotContain("buyer@example.test", csv);
        Assert.DoesNotContain("+7", csv);
    }

    private static async Task<(int SellerId, int OtherSellerId)> SeedSellersAsync(string suffix)
    {
        await using var setup = TestDbContextFactory.Create();
        var seller = new Seller(Slug.Create("report-seller-" + suffix), "Продавец отчёта", "Описание", "Наличные", "Курьером");
        var otherSeller = new Seller(Slug.Create("report-other-" + suffix), "Другой продавец", "Описание", "Наличные", "Курьером");
        setup.Sellers.AddRange(seller, otherSeller);
        await setup.SaveChangesAsync(CancellationToken.None);
        return (seller.Id, otherSeller.Id);
    }

    private static async Task<int> SeedOrderAsync(int sellerId, DateOnly date, long totalKopecks)
    {
        await using var setup = TestDbContextFactory.Create();
        var order = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), sellerId,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), DateTime.UtcNow);
        order.AddLine(null, null, "Товар", string.Empty, "SKU", totalKopecks, 1);
        setup.Orders.Add(order);
        await setup.SaveChangesAsync(CancellationToken.None);

        var createdAtUtc = DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
        await setup.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"Orders\" SET \"CreatedAtUtc\" = {createdAtUtc} WHERE \"Id\" = {order.Id}");

        return order.Id;
    }

    private static async Task ChangeStatusAsync(int orderId, OrderStatus status)
    {
        await using var db = TestDbContextFactory.Create();
        var order = await db.Orders.FirstAsync(o => o.Id == orderId);
        order.ChangeStatus(status, null);
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
