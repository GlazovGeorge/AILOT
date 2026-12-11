using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Reviews;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Customers;

public class CustomerConsoleServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_SearchByNameFragment_FindsCustomer()
    {
        var unique = Guid.NewGuid().ToString("N");
        var customerId = await SeedCustomerAsync($"Уникальное Имя {unique}", $"{unique}@example.test", "9990001122");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var page = await service.ListAsync(
            new CustomerConsoleFilter(unique, null), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == customerId);
    }

    /// <summary>
    /// Без ICU-коллации на <c>Customers.Name</c> поиск в консоли не находит клиента по имени
    /// в другом регистре кириллицы под локалью кластера <c>C</c>.
    /// </summary>
    [Fact]
    public async Task ListAsync_SearchByNameDifferentCyrillicCase_FindsCustomer()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var name = $"Юрка-{unique} Тестов";
        var customerId = await SeedCustomerAsync(name, $"{unique}@example.test", "9990001199");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var lower = await service.ListAsync(
            new CustomerConsoleFilter($"юрка-{unique}", null), "name", "asc", 1, 200, CancellationToken.None);
        var upper = await service.ListAsync(
            new CustomerConsoleFilter($"ЮРКА-{unique}", null), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(lower.Items, i => i.Id == customerId);
        Assert.Contains(upper.Items, i => i.Id == customerId);
    }

    [Fact]
    public async Task ListAsync_SearchByEmailFragment_FindsCustomer()
    {
        var unique = Guid.NewGuid().ToString("N");
        var email = $"search-{unique}@example.test";
        var customerId = await SeedCustomerAsync("Кто-то", email, "9990001133");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var page = await service.ListAsync(
            new CustomerConsoleFilter(email, null), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == customerId);
    }

    [Fact]
    public async Task ListAsync_SearchByPhoneDigits_NormalizesAndFindsCustomer()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var phone = "+7 (900) " + unique[..3] + "-" + unique[3..6] + "-" + unique[6..8] + "0";
        var customerId = await SeedCustomerAsync("Кто-то Ещё", $"{unique}@example.test", phone);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        // Ищем частью телефона в другом формате — нормализация должна свести оба к одним цифрам.
        var page = await service.ListAsync(
            new CustomerConsoleFilter(unique[..6], null), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == customerId);
    }

    [Fact]
    public async Task ListAsync_FilteredByStatus_ExcludesOtherStatus()
    {
        var unique = Guid.NewGuid().ToString("N");
        var activeId = await SeedCustomerAsync($"Активный {unique}", $"active-{unique}@example.test", "9990001144");
        var archivedId = await SeedCustomerAsync($"Архивный {unique}", $"archived-{unique}@example.test", "9990001155");

        await using (var db = TestDbContextFactory.Create())
        {
            var archived = await db.Customers.FindAsync([archivedId], CancellationToken.None);
            archived!.Archive();
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var readDb = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(readDb, new NoOpAuditLog(), new ReviewService(readDb, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var page = await service.ListAsync(
            new CustomerConsoleFilter(unique, CustomerStatus.Active), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == activeId);
        Assert.DoesNotContain(page.Items, i => i.Id == archivedId);
    }

    [Fact]
    public async Task ListAsync_ReportsOrderCount()
    {
        var unique = Guid.NewGuid().ToString("N");
        var customerId = await SeedCustomerAsync($"Заказчик {unique}", $"{unique}@example.test", "9990001166");
        await SeedOrderForCustomerAsync(customerId);
        await SeedOrderForCustomerAsync(customerId);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var page = await service.ListAsync(
            new CustomerConsoleFilter(unique, null), "name", "asc", 1, 200, CancellationToken.None);

        Assert.Equal(2, page.Items.Single(i => i.Id == customerId).OrderCount);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        Assert.Null(await service.GetAsync(-1, CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_CustomerWithOrders_ListsThemOnOrdersTab()
    {
        var unique = Guid.NewGuid().ToString("N");
        var customerId = await SeedCustomerAsync($"С заказами {unique}", $"{unique}@example.test", "9990001177");
        var orderId = await SeedOrderForCustomerAsync(customerId);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var details = await service.GetAsync(customerId, CancellationToken.None);

        Assert.NotNull(details);
        Assert.Contains(details.Orders, o => o.OrderId == orderId);
    }

    [Fact]
    public async Task CreateAsync_WithoutConsentBasis_LeavesConsentUnset()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var result = await service.CreateAsync(
            "Новый клиент", null, null, null, consentBasis: null, CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.Null(details!.ManualConsentAtUtc);
    }

    [Fact]
    public async Task CreateAsync_WithConsentBasis_RecordsConsent()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var result = await service.CreateAsync(
            "Новый клиент с согласием", null, null, null, consentBasis: "Согласие на бумаге, лично",
            CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.NotNull(details!.ManualConsentAtUtc);
        Assert.Equal("Согласие на бумаге, лично", details.ManualConsentBasis);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var result = await service.CreateAsync(" ", null, null, null, null, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_ValidRowVersion_UpdatesProfile()
    {
        var customerId = await SeedCustomerAsync("Старое имя", null, null);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.UpdateAsync(
            customerId, "Новое имя", null, null, "Комментарий", before!.RowVersion, CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(customerId, CancellationToken.None);
        Assert.Equal("Новое имя", after!.Name);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReturnsConflict()
    {
        var customerId = await SeedCustomerAsync("Конфликтное имя", null, null);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var stale = (await service.GetAsync(customerId, CancellationToken.None))!.RowVersion;

        // Меняем запись в обход сервиса — тот же приём, что CategoryAdminServiceTests
        // для устаревшего xmin.
        await using (var mutator = TestDbContextFactory.Create())
        {
            var customer = await mutator.Customers.FindAsync([customerId], CancellationToken.None);
            customer!.UpdateProfile("Кто-то успел раньше", null, null, null);
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        var result = await service.UpdateAsync(
            customerId, "Опоздавшее имя", null, null, null, stale, CancellationToken.None);

        Assert.True(result.Conflict);
    }

    [Fact]
    public async Task DeleteAsync_CustomerWithOrder_SetsOrderCustomerIdNullAndKeepsContactReadable()
    {
        var customerId = await SeedCustomerAsync("К удалению", null, null);
        var orderId = await SeedOrderForCustomerAsync(customerId);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var result = await service.DeleteAsync(customerId, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);

        await using var verify = TestDbContextFactory.Create();
        Assert.Null(await verify.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, CancellationToken.None));

        var order = await verify.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId, CancellationToken.None);
        Assert.Null(order.CustomerId);
        Assert.False(string.IsNullOrEmpty(order.Contact.Name));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsNotFound()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));

        var result = await service.DeleteAsync(-1, "owner-1", "Владелец", CancellationToken.None);

        Assert.Equal(CustomerConsoleOperationOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task BlockAsync_ActiveCustomer_BlocksAndAuditsWithoutPersonalData()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var customerId = await SeedCustomerAsync($"Блокируемый {unique}", $"block-{unique}@example.test", null);
        var audit = new RecordingAuditLog();

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, audit, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.BlockAsync(
            customerId, $"причина {unique}", before!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(customerId, CancellationToken.None);
        Assert.Equal(CustomerStatus.Blocked, after!.Status);
        Assert.Equal($"причина {unique}", after.BlockReason);
        Assert.NotNull(after.BlockedAtUtc);

        // В журнале — факт и идентификатор; ни имени, ни почты, ни причины.
        var record = Assert.Single(audit.Records);
        Assert.Equal("CustomerBlock", record.Action);
        Assert.Equal(customerId.ToString(), record.ObjectId);
        Assert.DoesNotContain(unique, record.Description);
    }

    [Fact]
    public async Task BlockAsync_EmptyReason_FailsAndKeepsActive()
    {
        var customerId = await SeedCustomerAsync("Без причины", null, null);

        await using var db = TestDbContextFactory.Create();
        var audit = new RecordingAuditLog();
        var service = new CustomerConsoleService(db, audit, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.BlockAsync(customerId, "  ", before!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.Equal(CustomerConsoleOperationOutcome.ValidationFailed, result.Outcome);
        Assert.Empty(audit.Records);
        await using var verify = TestDbContextFactory.Create();
        var stored = await verify.Customers.AsNoTracking().SingleAsync(c => c.Id == customerId, CancellationToken.None);
        Assert.Equal(CustomerStatus.Active, stored.Status);
    }

    [Fact]
    public async Task BlockAsync_StaleRowVersion_ReturnsConflictAndKeepsActive()
    {
        var customerId = await SeedCustomerAsync("Конфликт блокировки", null, null);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var stale = (await service.GetAsync(customerId, CancellationToken.None))!.RowVersion;

        await using (var mutator = TestDbContextFactory.Create())
        {
            var customer = await mutator.Customers.FindAsync([customerId], CancellationToken.None);
            customer!.UpdateProfile("Кто-то успел раньше", null, null, null);
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        var result = await service.BlockAsync(customerId, "причина", stale, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Conflict);
        await using var verify = TestDbContextFactory.Create();
        var stored = await verify.Customers.AsNoTracking().SingleAsync(c => c.Id == customerId, CancellationToken.None);
        Assert.Equal(CustomerStatus.Active, stored.Status);
    }

    [Fact]
    public async Task UnblockAsync_BlockedCustomer_ReturnsToActive()
    {
        var customerId = await SeedCustomerAsync("Разблокируемый", null, null);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var first = await service.GetAsync(customerId, CancellationToken.None);
        Assert.True((await service.BlockAsync(customerId, "причина", first!.RowVersion, "owner-1", "Владелец", CancellationToken.None)).Succeeded);
        var blocked = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.UnblockAsync(customerId, blocked!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(customerId, CancellationToken.None);
        Assert.Equal(CustomerStatus.Active, after!.Status);
        Assert.Null(after.BlockReason);
    }

    [Fact]
    public async Task MarkDocumentsCheckedAsync_StoresTypeMomentAndAuthor()
    {
        var customerId = await SeedCustomerAsync("Проверяемый", null, null);
        var audit = new RecordingAuditLog();

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, audit, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.MarkDocumentsCheckedAsync(
            customerId, "паспорт", before!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(customerId, CancellationToken.None);
        Assert.Equal(CustomerStatus.Active, after!.Status);
        Assert.Equal("паспорт", after.DocumentCheckType);
        Assert.Equal("Владелец", after.DocumentCheckByUserName);
        Assert.NotNull(after.DocumentCheckAtUtc);
        var record = Assert.Single(audit.Records);
        Assert.DoesNotContain("паспорт", record.Description);
    }

    [Fact]
    public async Task MarkDocumentsCheckedAsync_BlankType_FailsWithMessageWithoutParameterName()
    {
        var customerId = await SeedCustomerAsync("Пустой тип документа", null, null);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.MarkDocumentsCheckedAsync(
            customerId, " ", before!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.Equal(CustomerConsoleOperationOutcome.ValidationFailed, result.Outcome);
        var message = Assert.Single(result.Errors);
        Assert.Equal("Укажите, какой документ проверен.", message);
    }

    [Fact]
    public async Task BlockAsync_LinkedBuyer_ChangesSecurityStampSoOpenSessionEnds()
    {
        var unique = Guid.NewGuid().ToString("N");
        string userId;
        string stampBefore;
        await using (var seed = TestDbContextFactory.Create())
        {
            var user = new Market.Infrastructure.Identity.ApplicationUser
            {
                UserName = $"blocked-{unique}@example.test",
                NormalizedUserName = $"BLOCKED-{unique}@EXAMPLE.TEST",
                Email = $"blocked-{unique}@example.test",
                NormalizedEmail = $"BLOCKED-{unique}@EXAMPLE.TEST",
                SecurityStamp = Guid.NewGuid().ToString(),
            };
            seed.Users.Add(user);
            await seed.SaveChangesAsync(CancellationToken.None);
            userId = user.Id;
            stampBefore = user.SecurityStamp;
        }

        var customerId = await SeedCustomerAsync($"Покупатель {unique}", null, null);
        await using (var link = TestDbContextFactory.Create())
        {
            var customer = await link.Customers.FindAsync([customerId], CancellationToken.None);
            customer!.LinkUser(userId);
            await link.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerConsoleService(db, new NoOpAuditLog(), new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
        var before = await service.GetAsync(customerId, CancellationToken.None);

        var result = await service.BlockAsync(customerId, "причина", before!.RowVersion, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        await using var verify = TestDbContextFactory.Create();
        var stampAfter = await verify.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.SecurityStamp).SingleAsync(CancellationToken.None);
        Assert.NotEqual(stampBefore, stampAfter);
    }

    private sealed class RecordingAuditLog : IAuditLog
    {
        public List<AuditRecord> Records { get; } = [];

        public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }

    private static async Task<int> SeedCustomerAsync(string name, string? email, string? phone)
    {
        await using var db = TestDbContextFactory.Create();
        var customer = new Customer(name, email, phone, string.Empty);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(CancellationToken.None);
        return customer.Id;
    }

    private static async Task<int> SeedOrderForCustomerAsync(int customerId)
    {
        await using var db = TestDbContextFactory.Create();
        var seller = new Seller(
            Slug.Create("customer-console-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(CancellationToken.None);

        var contact = new CustomerContact("Тест Контакт", "+7 900 000-00-00", "order-contact@example.test", string.Empty);
        var order = new Order("ЗК-" + Random.Shared.Next(100000, 999999), Guid.NewGuid(), seller.Id, contact, DateTime.UtcNow);
        order.AddLine(null, null, "Товар", string.Empty, "SKU", 1000, 1);
        order.AttachCustomer(customerId);
        db.Orders.Add(order);
        await db.SaveChangesAsync(CancellationToken.None);

        return order.Id;
    }

    // Та же копия, что ProductConsoleServiceTests — своя реализация в каждом тестовом файле, не общий класс.
    private sealed class NoOpCacheInvalidator : ICatalogCacheInvalidator
    {
        public Task InvalidateProductAsync(
            string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerStateAsync(
            string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateSiteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidatePageAsync(string pageSlug, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateHomeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
