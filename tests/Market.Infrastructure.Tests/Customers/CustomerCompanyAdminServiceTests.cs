using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Customers;

public class CustomerCompanyAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task CreateAsync_ValidInn10Digits_Succeeds()
    {
        var customerId = await SeedCustomerAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.CreateAsync(customerId, "ООО Ромашка", "1234567890", CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.CreatedId);
    }

    [Theory]
    [InlineData("123456789")]
    [InlineData("12345678901")]
    [InlineData("123456789a")]
    public async Task CreateAsync_InvalidInn_ReturnsFailure(string inn)
    {
        var customerId = await SeedCustomerAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.CreateAsync(customerId, "ООО Ромашка", inn, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_Inn12Digits_Succeeds()
    {
        var customerId = await SeedCustomerAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.CreateAsync(customerId, "ИП Кто-то", "123456789012", CancellationToken.None);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_UnknownCustomer_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.CreateAsync(-1, "ООО Ромашка", "1234567890", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task ListAsync_SearchByNameFragment_FindsCompany()
    {
        var unique = Guid.NewGuid().ToString("N");
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, $"ООО Уникальное {unique}", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var page = await service.ListAsync(unique, "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == companyId);
    }

    /// <summary>
    /// Без ICU-коллации на <c>CustomerCompanies.Name</c> поиск юрлица в консоли не находит его
    /// по имени в другом регистре кириллицы под локалью кластера <c>C</c> — колонка задета той
    /// же миграцией, что и поиск по товару/клиенту, но своего регресса до этого теста не имела.
    /// </summary>
    [Fact]
    public async Task ListAsync_SearchByNameDifferentCyrillicCase_FindsCompany()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, $"ООО Юрка-{unique}", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var lower = await service.ListAsync($"юрка-{unique}", "name", "asc", 1, 200, CancellationToken.None);
        var upper = await service.ListAsync($"ЮРКА-{unique}", "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(lower.Items, i => i.Id == companyId);
        Assert.Contains(upper.Items, i => i.Id == companyId);
    }

    [Fact]
    public async Task ListAsync_SearchByInn_FindsCompany()
    {
        var uniqueInn = Random.Shared.Next(1000000000, int.MaxValue).ToString();
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, "ООО Найди меня по ИНН", uniqueInn);

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var page = await service.ListAsync(uniqueInn, "name", "asc", 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.Id == companyId);
    }

    [Fact]
    public async Task ListAsync_ReportsCustomerName()
    {
        var customerId = await SeedCustomerAsync("Клиент Юрлица Тест " + Guid.NewGuid().ToString("N"));
        var companyId = await SeedCompanyAsync(customerId, "ООО Проверка Имени", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());
        var details = await service.GetAsync(companyId, CancellationToken.None);

        Assert.NotNull(details);
        Assert.Equal(customerId, details!.CustomerId);
    }

    [Fact]
    public async Task ListByCustomerAsync_ReturnsOnlyThatCustomersCompanies()
    {
        var customerAId = await SeedCustomerAsync();
        var customerBId = await SeedCustomerAsync();
        var companyAId = await SeedCompanyAsync(customerAId, "ООО У Первого", "1234567890");
        await SeedCompanyAsync(customerBId, "ООО У Второго", "1234567891");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var list = await service.ListByCustomerAsync(customerAId, CancellationToken.None);

        Assert.Single(list);
        Assert.Equal(companyAId, list[0].Id);
    }

    [Fact]
    public async Task SearchCustomersAsync_EmptySearch_ReturnsEmpty()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.SearchCustomersAsync(null, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task SearchCustomersAsync_MatchingName_ReturnsCustomer()
    {
        var unique = Guid.NewGuid().ToString("N");
        var customerId = await SeedCustomerAsync($"Клиент Поиска {unique}");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.SearchCustomersAsync(unique, CancellationToken.None);

        Assert.Contains(result, o => o.Id == customerId);
    }

    [Fact]
    public async Task UpdateAsync_ValidRowVersion_UpdatesDetails()
    {
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, "ООО Старое", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());
        var before = await service.GetAsync(companyId, CancellationToken.None);

        var result = await service.UpdateAsync(companyId, "ООО Новое", "1234567891", before!.RowVersion, CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(companyId, CancellationToken.None);
        Assert.Equal("ООО Новое", after!.Name);
        Assert.Equal("1234567891", after.Inn);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReturnsConflict()
    {
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, "ООО Конфликт", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());
        var stale = (await service.GetAsync(companyId, CancellationToken.None))!.RowVersion;

        await using (var mutator = TestDbContextFactory.Create())
        {
            var company = await mutator.CustomerCompanies.FindAsync([companyId], CancellationToken.None);
            company!.UpdateDetails("ООО Опередили", "1234567892");
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        var result = await service.UpdateAsync(companyId, "ООО Опоздали", "1234567893", stale, CancellationToken.None);

        Assert.True(result.Conflict);
    }

    [Fact]
    public async Task DeleteAsync_ExistingCompany_RemovesIt()
    {
        var customerId = await SeedCustomerAsync();
        var companyId = await SeedCompanyAsync(customerId, "ООО К Удалению", "1234567890");

        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.DeleteAsync(companyId, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        await using var verify = TestDbContextFactory.Create();
        Assert.Null(await verify.CustomerCompanies.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == companyId, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_UnknownId_ReturnsNotFound()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new CustomerCompanyAdminService(db, new NoOpAuditLog());

        var result = await service.DeleteAsync(-1, "owner-1", "Владелец", CancellationToken.None);

        Assert.Equal(CustomerCompanyOperationOutcome.NotFound, result.Outcome);
    }

    private static async Task<int> SeedCustomerAsync(string? name = null)
    {
        await using var db = TestDbContextFactory.Create();
        var customer = new Customer(name ?? "Клиент Юрлица " + Guid.NewGuid().ToString("N"), null, null, string.Empty);
        db.Customers.Add(customer);
        await db.SaveChangesAsync(CancellationToken.None);
        return customer.Id;
    }

    private static async Task<int> SeedCompanyAsync(int customerId, string name, string inn)
    {
        await using var db = TestDbContextFactory.Create();
        var company = new CustomerCompany(customerId, name, inn);
        db.CustomerCompanies.Add(company);
        await db.SaveChangesAsync(CancellationToken.None);
        return company.Id;
    }
}
