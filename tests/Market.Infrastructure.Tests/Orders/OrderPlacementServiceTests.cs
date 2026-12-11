using Market.Application;
using Market.Domain;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Infrastructure.Tests.Orders;

public class OrderPlacementServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task PlaceAsync_ValidCart_CreatesOrderWithSequenceNumber()
    {
        int productId;
        await using (var setup = TestDbContextFactory.Create())
        {
            var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
            var seller = new Seller(
                Slug.Create("seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
            var product = new Product(
                Slug.Create("product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-1",
                "Кратко", "<p>Полно</p>", 15000, 3);
            setup.Categories.Add(category);
            setup.Sellers.Add(seller);
            setup.Products.Add(product);
            await setup.SaveChangesAsync(CancellationToken.None);
            productId = product.Id;
        }

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);
        var items = new[] { new CartItem(productId, null, 1) };

        var result = await service.PlaceAsync(contact, items, customerId: null, Guid.Empty, null, CancellationToken.None);

        var order = Assert.Single(result.Orders);
        Assert.StartsWith("ЗК-", order.Number);
        Assert.Equal(15000, order.TotalKopecks);

        await using var verify = TestDbContextFactory.Create();
        var persisted = await verify.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .FirstAsync(o => o.CheckoutReference == result.Reference, CancellationToken.None);
        Assert.Equal(order.Number, persisted.Number);
        var line = Assert.Single(persisted.Lines);
        Assert.Equal(productId, line.ProductId!.Value);
    }

    [Fact]
    public async Task PlaceAsync_CartWithTwoSellers_CreatesOneOrderPerSellerWithSharedReference()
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

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);
        var items = new[] { new CartItem(productAId, null, 1), new CartItem(productBId, null, 1) };

        // Регрессия: тот же CustomerContact передавался в new Order(...) для каждого продавца —
        // EF Core отказывался перепривязать уже отслеживаемую владеемую (OwnsOne) сущность
        // ко второму заказу. Один заказ на один товар одного продавца этот путь не задевал.
        var result = await service.PlaceAsync(contact, items, customerId: null, Guid.Empty, null, CancellationToken.None);

        Assert.Equal(2, result.Orders.Count);
        Assert.Equal(2, result.Orders.Select(o => o.Number).Distinct().Count());
        Assert.All(result.Orders, o => Assert.StartsWith("ЗК-", o.Number));

        await using var verify = TestDbContextFactory.Create();
        var persisted = await verify.Orders.AsNoTracking()
            .Where(o => o.CheckoutReference == result.Reference)
            .ToListAsync(CancellationToken.None);
        Assert.Equal(2, persisted.Count);
        Assert.Equal(persisted.Select(o => o.SellerId).ToHashSet().Count, persisted.Count);
    }

    [Fact]
    public async Task PlaceAsync_LoggedInBuyer_AttachesCustomerDirectlyAndSkipsDirectoryLookup()
    {
        int productId;
        int customerId;
        var consentAtUtc = new DateTime(2026, 8, 15, 10, 0, 0, DateTimeKind.Utc);
        await using (var setup = TestDbContextFactory.Create())
        {
            var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
            var seller = new Seller(
                Slug.Create("seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
            var product = new Product(
                Slug.Create("product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-1",
                "Кратко", "<p>Полно</p>", 15000, 3);
            var customer = new Customer("Покупатель", "buyer@example.test", "+70000000000", string.Empty);
            customer.SetConsent(consentAtUtc, "регистрация покупателя");
            setup.Categories.Add(category);
            setup.Sellers.Add(seller);
            setup.Products.Add(product);
            setup.Customers.Add(customer);
            await setup.SaveChangesAsync(CancellationToken.None);
            productId = product.Id;
            customerId = customer.Id;
        }

        await using var db = TestDbContextFactory.Create();
        var directory = new RecordingCustomerDirectory();
        var service = new OrderPlacementService(
            db, directory, new Market.Infrastructure.Catalog.PromoCodeService(db, new Market.Infrastructure.ConsoleAdmin.NoOpAuditLog()),
            NullLogger<OrderPlacementService>.Instance);
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);
        var items = new[] { new CartItem(productId, null, 1) };

        var result = await service.PlaceAsync(contact, items, customerId, Guid.Empty, null, CancellationToken.None);

        Assert.False(directory.AttachCalled);

        await using var verify = TestDbContextFactory.Create();
        var persisted = await verify.Orders.AsNoTracking()
            .SingleAsync(o => o.CheckoutReference == result.Reference, CancellationToken.None);
        Assert.Equal(customerId, persisted.CustomerId);
        Assert.Equal(consentAtUtc, persisted.ConsentAcceptedAtUtc);
    }

    // Код продавца А на корзине А+Б снижает только строки А; счётчик применений растёт один раз.
    [Fact]
    public async Task PlaceAsync_PromoCodeOfSellerA_DiscountsOnlySellerALinesAndCountsOnce()
    {
        var (productAId, productBId, codeId, word) = await SeedTwoSellersWithCodeAsync(maxUses: 1);

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);
        var items = new[] { new CartItem(productAId, null, 2), new CartItem(productBId, null, 1) };

        var result = await service.PlaceAsync(contact, items, customerId: null, Guid.Empty, word.ToLowerInvariant(), CancellationToken.None);

        await using var verify = TestDbContextFactory.Create();
        var orders = await verify.Orders.AsNoTracking().Include(o => o.Lines)
            .Where(o => o.CheckoutReference == result.Reference).ToListAsync(CancellationToken.None);
        var orderA = orders.Single(o => o.Lines.Any(l => l.ProductId == productAId));
        var orderB = orders.Single(o => o.Lines.Any(l => l.ProductId == productBId));
        Assert.Equal(word, orderA.PromoCode);
        Assert.Equal(2000 * 2, orderA.PromoDiscountKopecks);
        Assert.Equal(8000 * 2, orderA.TotalKopecks);
        Assert.Equal(string.Empty, orderB.PromoCode);
        Assert.Equal(25000, orderB.TotalKopecks);
        Assert.Equal(1, (await verify.PromoCodes.AsNoTracking().SingleAsync(c => c.Id == codeId, CancellationToken.None)).Uses);
    }

    // Лимит исчерпан — отказ с текстом, заказы не создаются.
    [Fact]
    public async Task PlaceAsync_ExhaustedPromoCode_RejectsWithoutOrders()
    {
        var (productAId, _, codeId, word) = await SeedTwoSellersWithCodeAsync(maxUses: 1);
        await using (var setup = TestDbContextFactory.Create())
        {
            await setup.Database.ExecuteSqlInterpolatedAsync($"""UPDATE "PromoCodes" SET "Uses" = 1 WHERE "Id" = {codeId}""");
        }

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);

        var ex = await Assert.ThrowsAsync<PromoCodeRejectedException>(() =>
            service.PlaceAsync(contact, [new CartItem(productAId, null, 1)], null, Guid.Empty, word, CancellationToken.None));

        Assert.Contains("исчерпан", ex.Message);
        await using var verify = TestDbContextFactory.Create();
        Assert.False(await verify.Orders.AsNoTracking().AnyAsync(o => o.Lines.Any(l => l.ProductId == productAId), CancellationToken.None));
    }

    // Повтор той же формы (та же ссылка оформления) — те же заказы, Uses не растёт дважды.
    [Fact]
    public async Task PlaceAsync_SameReferenceTwice_ReturnsSameOrdersAndCountsOnce()
    {
        var (productAId, _, codeId, word) = await SeedTwoSellersWithCodeAsync(maxUses: 5);
        var reference = Guid.NewGuid();
        var contact = new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty);
        var items = new[] { new CartItem(productAId, null, 1) };

        PlacedCheckout first;
        await using (var db1 = TestDbContextFactory.Create())
        {
            first = await CreateService(db1).PlaceAsync(contact, items, null, reference, word, CancellationToken.None);
        }

        await using var db2 = TestDbContextFactory.Create();
        var second = await CreateService(db2).PlaceAsync(contact, items, null, reference, word, CancellationToken.None);

        Assert.Equal(first.Reference, second.Reference);
        Assert.Equal(first.Orders.Select(o => o.Number), second.Orders.Select(o => o.Number));
        await using var verify = TestDbContextFactory.Create();
        Assert.Equal(1, await verify.Orders.AsNoTracking().CountAsync(o => o.CheckoutReference == reference, CancellationToken.None));
        Assert.Equal(1, (await verify.PromoCodes.AsNoTracking().SingleAsync(c => c.Id == codeId, CancellationToken.None)).Uses);
    }

    private static OrderPlacementService CreateService(MarketDbContext db) =>
        new(
            db, new NoOpCustomerDirectory(),
            new Market.Infrastructure.Catalog.PromoCodeService(db, new Market.Infrastructure.ConsoleAdmin.NoOpAuditLog()),
            NullLogger<OrderPlacementService>.Instance);

    private static async Task<(int ProductAId, int ProductBId, int CodeId, string Word)> SeedTwoSellersWithCodeAsync(int maxUses)
    {
        await using var setup = TestDbContextFactory.Create();
        var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var sellerA = new Seller(Slug.Create("seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание", "Наличные", "Курьером");
        var sellerB = new Seller(Slug.Create("seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание", "Наличные", "Курьером");
        var productA = new Product(Slug.Create("product-a-" + Guid.NewGuid().ToString("N")), sellerA, category, "Товар А", "SKU-A", "Кратко", "<p>Полно</p>", 10000, 5);
        var productB = new Product(Slug.Create("product-b-" + Guid.NewGuid().ToString("N")), sellerB, category, "Товар Б", "SKU-B", "Кратко", "<p>Полно</p>", 25000, 5);
        setup.Categories.Add(category);
        setup.Sellers.AddRange(sellerA, sellerB);
        setup.Products.AddRange(productA, productB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var word = "PL-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var code = new PromoCode(sellerA.Id, word, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), DiscountType.Percent, 20, maxUses, string.Empty);
        setup.PromoCodes.Add(code);
        await setup.SaveChangesAsync(CancellationToken.None);
        return (productA.Id, productB.Id, code.Id, word);
    }

    private sealed class NoOpCustomerDirectory : ICustomerDirectory
    {
        public Task AttachAsync(CustomerContact contact, IReadOnlyList<int> orderIds, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task BackfillAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class RecordingCustomerDirectory : ICustomerDirectory
    {
        public bool AttachCalled { get; private set; }

        public Task AttachAsync(CustomerContact contact, IReadOnlyList<int> orderIds, CancellationToken cancellationToken)
        {
            AttachCalled = true;
            return Task.CompletedTask;
        }

        public Task BackfillAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
