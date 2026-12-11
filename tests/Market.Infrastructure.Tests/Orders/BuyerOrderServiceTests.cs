using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Orders;

public class BuyerOrderServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_TwoCustomers_EachSeesOnlyOwnOrders()
    {
        var (userAId, orderAId, userBId, orderBId) = await SeedTwoCustomersWithOneOrderEachAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new BuyerOrderService(db, new OrderQueries(db), new SellerQueries(db));

        var pageA = await service.ListAsync(userAId, page: 1, CancellationToken.None);
        var pageB = await service.ListAsync(userBId, page: 1, CancellationToken.None);

        Assert.Contains(pageA.Items, i => i.Id == orderAId);
        Assert.DoesNotContain(pageA.Items, i => i.Id == orderBId);
        Assert.Contains(pageB.Items, i => i.Id == orderBId);
        Assert.DoesNotContain(pageB.Items, i => i.Id == orderAId);
    }

    [Fact]
    public async Task GetAsync_AnotherCustomersOrder_ReturnsNull()
    {
        var (_, orderAId, userBId, _) = await SeedTwoCustomersWithOneOrderEachAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new BuyerOrderService(db, new OrderQueries(db), new SellerQueries(db));

        // Регрессия изоляции: чужой заказ по прямому идентификатору неотличим
        // от несуществующего — вызывающая сторона отвечает 404, не 403 и не 200 с чужими данными.
        var details = await service.GetAsync(userBId, orderAId, CancellationToken.None);

        Assert.Null(details);
    }

    [Fact]
    public async Task ListAsync_UserWithoutLinkedCustomer_ReturnsEmptyPageWithoutThrowing()
    {
        await using var setup = TestDbContextFactory.Create();
        var user = new ApplicationUser { UserName = "unlinked-" + Guid.NewGuid() + "@example.test" };
        user.Email = user.UserName;
        setup.Users.Add(user);
        await setup.SaveChangesAsync(CancellationToken.None);

        await using var db = TestDbContextFactory.Create();
        var service = new BuyerOrderService(db, new OrderQueries(db), new SellerQueries(db));

        var page = await service.ListAsync(user.Id, page: 1, CancellationToken.None);

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task ListAsync_CheckoutWithTwoSellers_ReportsPositionAndTotalAcrossBothOrders()
    {
        int productAId, productBId;
        await using (var setup = TestDbContextFactory.Create())
        {
            var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
            var sellerA = new Seller(
                Slug.Create("seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание", "Наличные", "Курьером");
            var sellerB = new Seller(
                Slug.Create("seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание", "Наличные", "Курьером");
            var productA = new Product(
                Slug.Create("product-a-" + Guid.NewGuid().ToString("N")), sellerA, category, "Товар А", "SKU-A",
                "Кратко", "<p>Полно</p>", 10000, 3);
            var productB = new Product(
                Slug.Create("product-b-" + Guid.NewGuid().ToString("N")), sellerB, category, "Товар Б", "SKU-B",
                "Кратко", "<p>Полно</p>", 25000, 3);
            setup.Categories.Add(category);
            setup.Sellers.AddRange(sellerA, sellerB);
            setup.Products.AddRange(productA, productB);
            await setup.SaveChangesAsync(CancellationToken.None);
            productAId = productA.Id;
            productBId = productB.Id;
        }

        var user = new ApplicationUser { UserName = "buyer-checkout-" + Guid.NewGuid() + "@example.test" };
        int customerId;
        await using (var setup = TestDbContextFactory.Create())
        {
            user.Email = user.UserName;
            setup.Users.Add(user);
            var customer = new Customer("Покупатель", user.Email, "+70000000003", string.Empty);
            customer.LinkUser(user.Id);
            setup.Customers.Add(customer);
            await setup.SaveChangesAsync(CancellationToken.None);
            customerId = customer.Id;
        }

        var reference = Guid.NewGuid();
        var consentAcceptedAtUtc = DateTime.UtcNow;
        int orderAId, orderBId;
        await using (var db = TestDbContextFactory.Create())
        {
            var productA = await db.Products.Include(p => p.Seller).FirstAsync(p => p.Id == productAId);
            var productB = await db.Products.Include(p => p.Seller).FirstAsync(p => p.Id == productBId);

            var orderA = new Order(
                "ЗК-" + Random.Shared.Next(100000, 999999), reference, productA.Seller.Id,
                new CustomerContact("Покупатель", "+70000000003", user.Email!, string.Empty), consentAcceptedAtUtc);
            orderA.AttachCustomer(customerId);
            orderA.AddLine(productA.Id, null, productA.Name, string.Empty, productA.Sku, 10000, 1);

            var orderB = new Order(
                "ЗК-" + Random.Shared.Next(100000, 999999), reference, productB.Seller.Id,
                new CustomerContact("Покупатель", "+70000000003", user.Email!, string.Empty), consentAcceptedAtUtc);
            orderB.AttachCustomer(customerId);
            orderB.AddLine(productB.Id, null, productB.Name, string.Empty, productB.Sku, 25000, 1);

            db.Orders.AddRange(orderA, orderB);
            await db.SaveChangesAsync(CancellationToken.None);
            orderAId = orderA.Id;
            orderBId = orderB.Id;
        }

        await using var readDb = TestDbContextFactory.Create();
        var service = new BuyerOrderService(readDb, new OrderQueries(readDb), new SellerQueries(readDb));

        var page = await service.ListAsync(user.Id, page: 1, CancellationToken.None);

        var itemA = page.Items.Single(i => i.Id == orderAId);
        var itemB = page.Items.Single(i => i.Id == orderBId);
        Assert.Equal(2, itemA.CheckoutTotal);
        Assert.Equal(2, itemB.CheckoutTotal);
        Assert.Equal([1, 2], new[] { itemA.CheckoutPosition, itemB.CheckoutPosition }.Order());
    }

    [Fact]
    public async Task GetAsync_LineProductStillExists_CarriesProductAndVariantIdForReorder()
    {
        var (userAId, orderAId, _, _) = await SeedTwoCustomersWithOneOrderEachAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new BuyerOrderService(db, new OrderQueries(db), new SellerQueries(db));

        var details = await service.GetAsync(userAId, orderAId, CancellationToken.None);

        var line = Assert.Single(details!.Lines);
        Assert.NotNull(line.ProductId);
        Assert.Null(line.VariantId);
    }

    [Fact]
    public async Task GetAsync_LineProductDeletedAfterOrder_ProductIdIsNull()
    {
        var (userAId, orderAId, _, _) = await SeedTwoCustomersWithOneOrderEachAsync();

        // Товар удалён после заказа — снимок строки остаётся, ссылка на живой каталог гаснет
        // (тем же приёмом, что и в живом продукте: FK ON DELETE SET NULL на OrderLines.ProductId).
        await using (var setup = TestDbContextFactory.Create())
        {
            var line = await setup.OrderLines.SingleAsync(l => l.OrderId == orderAId);
            setup.Entry(line).Property("ProductId").CurrentValue = null;
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new BuyerOrderService(db, new OrderQueries(db), new SellerQueries(db));

        var details = await service.GetAsync(userAId, orderAId, CancellationToken.None);

        var line2 = Assert.Single(details!.Lines);
        Assert.Null(line2.ProductId);
        Assert.NotEmpty(line2.ProductName);
    }

    private static async Task<(string UserAId, int OrderAId, string UserBId, int OrderBId)> SeedTwoCustomersWithOneOrderEachAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-1",
            "Кратко", "<p>Полно</p>", 15000, 3);
        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.Add(product);

        var userA = new ApplicationUser { UserName = "buyer-a-" + Guid.NewGuid() + "@example.test" };
        userA.Email = userA.UserName;
        var userB = new ApplicationUser { UserName = "buyer-b-" + Guid.NewGuid() + "@example.test" };
        userB.Email = userB.UserName;
        setup.Users.AddRange(userA, userB);

        var customerA = new Customer("Покупатель А", userA.Email, "+70000000001", string.Empty);
        var customerB = new Customer("Покупатель Б", userB.Email, "+70000000002", string.Empty);
        setup.Customers.AddRange(customerA, customerB);
        await setup.SaveChangesAsync(CancellationToken.None);

        customerA.LinkUser(userA.Id);
        customerB.LinkUser(userB.Id);
        await setup.SaveChangesAsync(CancellationToken.None);

        var consentAcceptedAtUtc = DateTime.UtcNow;
        var orderA = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id,
            new CustomerContact("Покупатель А", "+70000000001", userA.Email!, string.Empty), consentAcceptedAtUtc);
        orderA.AttachCustomer(customerA.Id);
        orderA.AddLine(product.Id, null, product.Name, string.Empty, product.Sku, 15000, 1);

        var orderB = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id,
            new CustomerContact("Покупатель Б", "+70000000002", userB.Email!, string.Empty), consentAcceptedAtUtc);
        orderB.AttachCustomer(customerB.Id);
        orderB.AddLine(product.Id, null, product.Name, string.Empty, product.Sku, 15000, 1);

        setup.Orders.AddRange(orderA, orderB);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (userA.Id, orderA.Id, userB.Id, orderB.Id);
    }
}
