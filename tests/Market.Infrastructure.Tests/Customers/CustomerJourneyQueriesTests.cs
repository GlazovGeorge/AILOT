using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Customers;

public class CustomerJourneyQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task ForCustomerAsync_TwoOrdersAndOneStatusChange_ReturnsFourEvents()
    {
        var customerId = await SeedCustomerAsync();
        await SeedOrderForCustomerAsync(customerId, changeStatus: false);
        await SeedOrderForCustomerAsync(customerId, changeStatus: true);

        await using var db = TestDbContextFactory.Create();
        var queries = new CustomerJourneyQueries(db);

        var events = await queries.ForCustomerAsync(customerId, null, null, null, CancellationToken.None);

        Assert.Equal(4, events.Count);
        Assert.Single(events, e => e.Type == CustomerJourneyEventType.CustomerCreated);
        Assert.Equal(2, events.Count(e => e.Type == CustomerJourneyEventType.OrderPlaced));
        Assert.Single(events, e => e.Type == CustomerJourneyEventType.OrderStatusChanged);
    }

    [Fact]
    public async Task ForCustomerAsync_TypeFilter_NarrowsToRequestedTypes()
    {
        var customerId = await SeedCustomerAsync();
        await SeedOrderForCustomerAsync(customerId, changeStatus: true);

        await using var db = TestDbContextFactory.Create();
        var queries = new CustomerJourneyQueries(db);

        var events = await queries.ForCustomerAsync(
            customerId, null, null, [CustomerJourneyEventType.OrderStatusChanged], CancellationToken.None);

        Assert.Single(events);
        Assert.Equal(CustomerJourneyEventType.OrderStatusChanged, events[0].Type);
    }

    [Fact]
    public async Task ForCustomerAsync_DateRangeExcludingEvent_ReturnsEmpty()
    {
        var customerId = await SeedCustomerAsync();

        await using var db = TestDbContextFactory.Create();
        var queries = new CustomerJourneyQueries(db);

        var farFuture = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1));
        var events = await queries.ForCustomerAsync(customerId, farFuture, farFuture, null, CancellationToken.None);

        Assert.Empty(events);
    }

    [Fact]
    public async Task ForCustomerAsync_ConsoleActionFromAudit_AppearsInTimeline()
    {
        var customerId = await SeedCustomerAsync();

        await using (var db = TestDbContextFactory.Create())
        {
            var auditLog = new AuditLogService(db);
            await auditLog.WriteAsync(
                new AuditRecord("owner-1", "Владелец", "CustomerNote", "Customer", customerId.ToString(), "Клиент отмечен для проверки"),
                CancellationToken.None);
        }

        await using var queryDb = TestDbContextFactory.Create();
        var queries = new CustomerJourneyQueries(queryDb);

        var events = await queries.ForCustomerAsync(customerId, null, null, null, CancellationToken.None);

        var consoleEvent = Assert.Single(events, e => e.Type == CustomerJourneyEventType.ConsoleAction);
        Assert.Equal("Клиент отмечен для проверки", consoleEvent.AuditDescription);
    }

    [Fact]
    public async Task ListCustomersAsync_CustomerWithLaterOrderEvent_ShowsOrderAsLastAction()
    {
        var customerId = await SeedCustomerAsync();
        await SeedOrderForCustomerAsync(customerId, changeStatus: false);

        await using var db = TestDbContextFactory.Create();
        var queries = new CustomerJourneyQueries(db);

        var page = await queries.ListCustomersAsync(1, CancellationToken.None);

        var summary = Assert.Single(page.Items, s => s.CustomerId == customerId);
        Assert.Equal(CustomerJourneyEventType.OrderStatusChanged, summary.LastActionType);
    }

    private static async Task<int> SeedCustomerAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var customer = new Customer("Клиент пути " + Guid.NewGuid().ToString("N")[..8], null, null, string.Empty);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(CancellationToken.None);
        return customer.Id;
    }

    private static async Task SeedOrderForCustomerAsync(int customerId, bool changeStatus)
    {
        await using var db = TestDbContextFactory.Create();
        var seller = new Seller(
            Slug.Create("journey-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(CancellationToken.None);

        var contact = new CustomerContact("Тест Контакт", "+7 900 000-00-00", "journey-contact@example.test", string.Empty);
        var order = new Order("ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id, contact, DateTime.UtcNow);
        order.AddLine(null, null, "Товар", string.Empty, "SKU", 1000, 1);
        order.AttachCustomer(customerId);
        if (changeStatus)
        {
            order.ChangeStatus(OrderStatus.Accepted, null);
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
