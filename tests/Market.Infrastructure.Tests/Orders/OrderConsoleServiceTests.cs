using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Orders;

public class OrderConsoleServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_NoFilter_ReturnsOrdersOfBothSellers()
    {
        var (_, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(EmptyFilter(), "date", "desc", pageNumber: 1, pageSize: 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == orderAId);
        Assert.Contains(page.Items, i => i.Id == orderBId);
    }

    [Fact]
    public async Task ListAsync_ReportsLineCountWithoutIncludingLines()
    {
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(EmptyFilter(), "date", "desc", pageNumber: 1, pageSize: 200, CancellationToken.None);

        var item = page.Items.Single(i => i.Id == orderAId);
        Assert.Equal(1, item.LineCount);
    }

    [Fact]
    public async Task ListAsync_FilteredBySeller_ReturnsOnlyThatSellersOrders()
    {
        var (sellerAId, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(
            EmptyFilter() with { SellerId = sellerAId }, "date", "desc", pageNumber: 1, pageSize: 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == orderAId);
        Assert.DoesNotContain(page.Items, i => i.Id == orderBId);
    }

    [Fact]
    public async Task ListAsync_FilteredByNumber_MatchesSubstring()
    {
        var reference = Guid.NewGuid();
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(reference);

        await using var readDb = TestDbContextFactory.Create();
        var number = await readDb.Orders.Where(o => o.Id == orderAId).Select(o => o.Number).SingleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(
            EmptyFilter() with { Number = number[..^2] }, "date", "desc", pageNumber: 1, pageSize: 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == orderAId);
    }

    [Fact]
    public async Task ListAsync_TwoOrdersOfOneCheckout_ReportsPositionAndTotal()
    {
        var reference = Guid.NewGuid();
        var (_, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(reference);

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(
            EmptyFilter() with { CheckoutReference = reference }, "date", "desc", pageNumber: 1, pageSize: 200, CancellationToken.None);

        Assert.Equal(2, page.Items.Count);
        var itemA = page.Items.Single(i => i.Id == orderAId);
        var itemB = page.Items.Single(i => i.Id == orderBId);
        Assert.Equal(2, itemA.CheckoutTotal);
        Assert.Equal(2, itemB.CheckoutTotal);
        Assert.Equal([1, 2], new[] { itemA.CheckoutPosition, itemB.CheckoutPosition }.Order());
    }

    [Fact]
    public async Task ListAsync_SortByTotalAscending_OrdersCheapestFirst()
    {
        var reference = Guid.NewGuid();
        var (_, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(reference);

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var page = await service.ListAsync(
            EmptyFilter() with { CheckoutReference = reference }, "total", "asc",
            pageNumber: 1, pageSize: 200, CancellationToken.None);

        // Товар А — 100,00 (10000 копеек), товар Б — 250,00 (25000 копеек) — см. SeedTwoSellerOrdersAsync.
        Assert.Equal([orderAId, orderBId], page.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        Assert.Null(await service.GetAsync(-1, CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_ReturnsSellerNameLinesAndCreationHistoryEntry()
    {
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var details = await service.GetAsync(orderAId, CancellationToken.None);

        Assert.NotNull(details);
        Assert.Equal("Продавец А", details!.SellerName);
        Assert.Single(details.Lines);
        Assert.Single(details.StatusHistory);
        Assert.Equal("Оформление заказа", details.StatusHistory[0].ChangedByDisplayName);
        Assert.Null(details.StatusHistory[0].FromStatus);
        Assert.Equal(OrderStatus.New, details.StatusHistory[0].ToStatus);
    }

    [Fact]
    public async Task ChangeStatusAsync_UnknownId_ReturnsNotFound()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var result = await service.ChangeStatusAsync(-1, OrderStatus.Accepted, "owner", "Владелец", CancellationToken.None);

        Assert.Equal(OrderConsoleOperationOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task ChangeStatusAsync_DisallowedTransition_ReturnsInvalidTransitionWithoutThrowing()
    {
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var result = await service.ChangeStatusAsync(orderAId, OrderStatus.Completed, "owner", "Владелец", CancellationToken.None);

        Assert.Equal(OrderConsoleOperationOutcome.InvalidTransition, result.Outcome);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public async Task ChangeStatusAsync_AllowedTransition_UpdatesStatusAndWritesHistoryEntryWithActor()
    {
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var result = await service.ChangeStatusAsync(orderAId, OrderStatus.Accepted, "owner-1", "Владелец", CancellationToken.None);
        Assert.Equal(OrderConsoleOperationOutcome.Success, result.Outcome);

        await using var readDb = TestDbContextFactory.Create();
        var readService = new OrderConsoleService(readDb, new NoOpAuditLog());
        var details = await readService.GetAsync(orderAId, CancellationToken.None);

        Assert.NotNull(details);
        Assert.Equal(OrderStatus.Accepted, details!.Status);
        Assert.Equal(2, details.StatusHistory.Count);
        Assert.Equal(OrderStatus.Accepted, details.StatusHistory[^1].ToStatus);
    }

    [Fact]
    public async Task ExportAsync_ReturnsExactlyTheFilteredSet()
    {
        var (sellerAId, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        var rows = await service.ExportAsync(EmptyFilter() with { SellerId = sellerAId }, CancellationToken.None);

        Assert.All(rows, r => Assert.Equal("Продавец А", r.SellerName));
        Assert.DoesNotContain(rows, r => r.SellerName == "Продавец Б");
        Assert.Equal(1, rows.Single(r => r.SellerName == "Продавец А").LineCount);
    }

    [Fact]
    public async Task ForPeriodAsync_BoundaryIsInclusiveLowerExclusiveUpper()
    {
        var (_, _, orderAId, _) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var readDb = TestDbContextFactory.Create();
        var createdAtUtc = await readDb.Orders.Where(o => o.Id == orderAId).Select(o => o.CreatedAtUtc).SingleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());

        // Период календаря заказов — точный интервал UTC [from, to), не календарная
        // дата — сдвиг на минимальную единицу, которую хранит и различает Postgres `timestamp`
        // (1 микросекунда = 10 тиков .NET; меньшая дельта округляется Npgsql при отправке
        // параметра и границу не проверяет), должен переключать включение/исключение.
        const long microsecond = 10;

        var includedByLowerBound = await service.ForPeriodAsync(
            createdAtUtc, createdAtUtc.AddSeconds(1), status: null, sellerId: null, CancellationToken.None);
        Assert.Contains(includedByLowerBound, i => i.Id == orderAId);

        var excludedByLowerBound = await service.ForPeriodAsync(
            createdAtUtc.AddTicks(microsecond), createdAtUtc.AddSeconds(1), status: null, sellerId: null, CancellationToken.None);
        Assert.DoesNotContain(excludedByLowerBound, i => i.Id == orderAId);

        var excludedByUpperBound = await service.ForPeriodAsync(
            createdAtUtc.AddSeconds(-1), createdAtUtc, status: null, sellerId: null, CancellationToken.None);
        Assert.DoesNotContain(excludedByUpperBound, i => i.Id == orderAId);

        var includedByUpperBound = await service.ForPeriodAsync(
            createdAtUtc.AddSeconds(-1), createdAtUtc.AddTicks(microsecond), status: null, sellerId: null, CancellationToken.None);
        Assert.Contains(includedByUpperBound, i => i.Id == orderAId);
    }

    [Fact]
    public async Task ForPeriodAsync_FiltersBySellerAndStatus()
    {
        var (sellerAId, _, orderAId, orderBId) = await SeedTwoSellerOrdersAsync(Guid.NewGuid());

        await using var readDb = TestDbContextFactory.Create();
        var createdAtUtc = await readDb.Orders.Where(o => o.Id == orderAId).Select(o => o.CreatedAtUtc).SingleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new OrderConsoleService(db, new NoOpAuditLog());
        var wideWindow = (createdAtUtc.AddMinutes(-1), createdAtUtc.AddMinutes(1));

        var bySeller = await service.ForPeriodAsync(
            wideWindow.Item1, wideWindow.Item2, status: null, sellerId: sellerAId, CancellationToken.None);
        Assert.Contains(bySeller, i => i.Id == orderAId);
        Assert.DoesNotContain(bySeller, i => i.Id == orderBId);

        var byStatus = await service.ForPeriodAsync(
            wideWindow.Item1, wideWindow.Item2, status: OrderStatus.Accepted, sellerId: null, CancellationToken.None);
        Assert.DoesNotContain(byStatus, i => i.Id == orderAId);
        Assert.DoesNotContain(byStatus, i => i.Id == orderBId);
    }

    private static OrderConsoleFilter EmptyFilter() => new(null, null, null, null, null, null);

    private static async Task<(int SellerAId, int SellerBId, int OrderAId, int OrderBId)> SeedTwoSellerOrdersAsync(
        Guid reference)
    {
        await using var setup = TestDbContextFactory.Create();

        var userA = new ApplicationUser { UserName = "console-order-seller-a-" + Guid.NewGuid() + "@example.test" };
        userA.Email = userA.UserName;
        var userB = new ApplicationUser { UserName = "console-order-seller-b-" + Guid.NewGuid() + "@example.test" };
        userB.Email = userB.UserName;
        setup.Users.AddRange(userA, userB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var sellerA = Seller.Register(
            Slug.Create("console-order-seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание", userA.Id);
        sellerA.Approve();
        var sellerB = Seller.Register(
            Slug.Create("console-order-seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание", userB.Id);
        sellerB.Approve();
        setup.Sellers.AddRange(sellerA, sellerB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var consentAcceptedAtUtc = DateTime.UtcNow;
        var orderA = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerA.Id,
            new CustomerContact("Покупатель А", "+70000000001", "buyer-a@example.test", string.Empty), consentAcceptedAtUtc);
        orderA.AddLine(null, null, "Товар А", string.Empty, "SKU-A", 10000, 1);
        var orderB = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerB.Id,
            new CustomerContact("Покупатель Б", "+70000000002", "buyer-b@example.test", string.Empty), consentAcceptedAtUtc);
        orderB.AddLine(null, null, "Товар Б", string.Empty, "SKU-B", 25000, 1);
        setup.Orders.AddRange(orderA, orderB);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (sellerA.Id, sellerB.Id, orderA.Id, orderB.Id);
    }
}
