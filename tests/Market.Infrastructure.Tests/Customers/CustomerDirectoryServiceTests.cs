using Market.Domain;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Infrastructure.Tests.Customers;

public class CustomerDirectoryServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task AttachAsync_NoExistingCustomer_CreatesOneAndAttachesOrder()
    {
        var contact = UniqueContact();
        var orderId = await SeedOrderAsync(contact);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
        await service.AttachAsync(contact, [orderId], CancellationToken.None);

        await using var verify = TestDbContextFactory.Create();
        var order = await verify.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        Assert.NotNull(order.CustomerId);

        var customer = await verify.Customers.AsNoTracking()
            .SingleAsync(c => c.Id == order.CustomerId, CancellationToken.None);
        Assert.Equal(ContactNormalizer.NormalizeEmail(contact.Email), customer.NormalizedEmail);
    }

    [Fact]
    public async Task AttachAsync_SecondOrderSameEmail_AttachesToSameCustomer()
    {
        var contact = UniqueContact();
        var firstOrderId = await SeedOrderAsync(contact);
        var secondContact = new CustomerContact("Другое имя", "+7 999 111-22-33", contact.Email, string.Empty);
        var secondOrderId = await SeedOrderAsync(secondContact);

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.AttachAsync(contact, [firstOrderId], CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.AttachAsync(secondContact, [secondOrderId], CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var orders = await verify.Orders.AsNoTracking()
            .Where(o => o.Id == firstOrderId || o.Id == secondOrderId)
            .ToListAsync(CancellationToken.None);
        Assert.Equal(2, orders.Count);
        Assert.Equal(orders[0].CustomerId, orders[1].CustomerId);
        Assert.NotNull(orders[0].CustomerId);

        var customerCount = await verify.Customers.AsNoTracking()
            .CountAsync(c => c.Id == orders[0].CustomerId, CancellationToken.None);
        Assert.Equal(1, customerCount);
    }

    [Fact]
    public async Task AttachAsync_EmailAndPhoneMatchDifferentCustomers_AttachesByEmail()
    {
        var emailCustomerContact = UniqueContact();
        var emailCustomerOrderId = await SeedOrderAsync(emailCustomerContact);
        var phoneCustomerContact = UniqueContact();
        var phoneCustomerOrderId = await SeedOrderAsync(phoneCustomerContact);

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.AttachAsync(emailCustomerContact, [emailCustomerOrderId], CancellationToken.None);
            await service.AttachAsync(phoneCustomerContact, [phoneCustomerOrderId], CancellationToken.None);
        }

        // Один контакт несёт почту первого клиента и телефон второго — конфликтующее совпадение.
        var conflictingContact = new CustomerContact(
            "Третье имя", phoneCustomerContact.Phone, emailCustomerContact.Email, string.Empty);
        var conflictingOrderId = await SeedOrderAsync(conflictingContact);

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.AttachAsync(conflictingContact, [conflictingOrderId], CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var conflictingOrder = await verify.Orders.AsNoTracking()
            .SingleAsync(o => o.Id == conflictingOrderId, CancellationToken.None);
        var emailCustomerOrder = await verify.Orders.AsNoTracking()
            .SingleAsync(o => o.Id == emailCustomerOrderId, CancellationToken.None);
        Assert.Equal(emailCustomerOrder.CustomerId, conflictingOrder.CustomerId);
    }

    // BackfillAsync проходит по ВСЕЙ таблице заказов без клиента — на живой `market2_test`
    // (общей с остальными наборами тестов, не очищаемой между прогонами, см. TestDbContextFactory)
    // это не десяток строк, а весь исторический хвост. Два прогона в одном тесте — тяжёлый первый
    // (переносит весь хвост) и почти бесплатный второй (проверяет идемпотентность на том, что
    // первый уже перенёс) — вместо двух тестов с двумя дорогими полными проходами.
    [Fact]
    public async Task BackfillAsync_RunTwice_AttachesPendingOrderAndStaysIdempotent()
    {
        var contact = UniqueContact();
        var orderId = await SeedOrderAsync(contact);

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.BackfillAsync(CancellationToken.None);
        }

        int customerIdAfterFirstRun;
        await using (var verify = TestDbContextFactory.Create())
        {
            var order = await verify.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
            Assert.NotNull(order.CustomerId);
            customerIdAfterFirstRun = order.CustomerId!.Value;
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new CustomerDirectoryService(db, NullLogger<CustomerDirectoryService>.Instance);
            await service.BackfillAsync(CancellationToken.None);
        }

        await using var verifyAgain = TestDbContextFactory.Create();
        var orderAfterSecondRun = await verifyAgain.Orders.AsNoTracking()
            .SingleAsync(o => o.Id == orderId, CancellationToken.None);
        Assert.Equal(customerIdAfterFirstRun, orderAfterSecondRun.CustomerId);
        var customerCount = await verifyAgain.Customers.AsNoTracking()
            .CountAsync(c => c.Id == customerIdAfterFirstRun, CancellationToken.None);
        Assert.Equal(1, customerCount);
    }

    private static CustomerContact UniqueContact()
    {
        var unique = Guid.NewGuid().ToString("N");
        return new CustomerContact(
            "Тест Контакт", "+7 900 " + unique[..3] + "-" + unique[3..5] + "-" + unique[5..7],
            $"contact-{unique}@example.test", string.Empty);
    }

    private static async Task<int> SeedOrderAsync(CustomerContact contact)
    {
        await using var db = TestDbContextFactory.Create();
        var seller = new Seller(
            Slug.Create("customer-directory-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(CancellationToken.None);

        var order = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id, contact, DateTime.UtcNow);
        order.AddLine(null, null, "Товар", string.Empty, "SKU", 1000, 1);
        db.Orders.Add(order);
        await db.SaveChangesAsync(CancellationToken.None);

        return order.Id;
    }
}
