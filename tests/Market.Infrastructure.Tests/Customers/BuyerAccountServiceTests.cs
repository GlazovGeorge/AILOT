using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Reviews;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Customers;

public class BuyerAccountServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task LinkOrCreateCustomerAsync_NoExistingCustomer_CreatesLinkedCustomerFromNameClaim()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email, "Имя из формы регистрации");

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
            await service.LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var customer = await verify.Customers.AsNoTracking()
            .SingleAsync(c => c.UserId == userId, CancellationToken.None);
        Assert.Equal("Имя из формы регистрации", customer.Name);
        Assert.Equal(ContactNormalizer.NormalizeEmail(email), customer.NormalizedEmail);
        Assert.NotNull(customer.ConsentAtUtc);
        Assert.Equal("регистрация покупателя", customer.ConsentBasis);
    }

    [Fact]
    public async Task LinkOrCreateCustomerAsync_ExistingGuestCustomerSameEmail_LinksWithoutDuplicating()
    {
        var email = UniqueEmail();
        var guestCustomer = new Customer("Гость по прежнему заказу", email, null, string.Empty);
        await using (var setup = TestDbContextFactory.Create())
        {
            setup.Customers.Add(guestCustomer);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        var userId = await SeedUserAsync(email, "Имя из формы регистрации");

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()));
            await service.LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var normalizedEmail = ContactNormalizer.NormalizeEmail(email);
        var customerCount = await verify.Customers.AsNoTracking()
            .CountAsync(c => c.NormalizedEmail == normalizedEmail, CancellationToken.None);
        Assert.Equal(1, customerCount);

        var customer = await verify.Customers.AsNoTracking()
            .SingleAsync(c => c.NormalizedEmail == normalizedEmail, CancellationToken.None);
        Assert.Equal(userId, customer.UserId);
        // Гостевая запись найдена, а не создана заново — имя из старого заказа остаётся как есть,
        // не подменяется именем из формы регистрации.
        Assert.Equal("Гость по прежнему заказу", customer.Name);
    }

    [Fact]
    public async Task UpdateProfileAsync_ValidInput_UpdatesNameAndPhoneNotEmail()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email, "Старое имя");
        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog())).LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var result = await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()))
                .UpdateProfileAsync(userId, "Новое имя", "+7 900 123-45-67", CancellationToken.None);
            Assert.True(result.Succeeded);
        }

        await using var verify = TestDbContextFactory.Create();
        var customer = await verify.Customers.AsNoTracking()
            .SingleAsync(c => c.UserId == userId, CancellationToken.None);
        Assert.Equal("Новое имя", customer.Name);
        Assert.Equal("+7 900 123-45-67", customer.Phone);
        Assert.Equal(email, customer.Email);
    }

    [Fact]
    public async Task DeleteCustomerAsync_RemovesLinkedCustomerRow()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email, "Покупатель на удаление");
        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog())).LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog())).DeleteCustomerAsync(userId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var stillExists = await verify.Customers.AsNoTracking().AnyAsync(c => c.UserId == userId, CancellationToken.None);
        Assert.False(stillExists);
    }

    [Fact]
    public async Task GetProfileAsync_BlockedCustomer_ReportsBlocked()
    {
        var userId = await SeedUserAsync(UniqueEmail(), "Заблокированный покупатель");
        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog())).LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var customer = await db.Customers.SingleAsync(c => c.UserId == userId, CancellationToken.None);
            customer.Block("причина", DateTime.UtcNow);
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var read = TestDbContextFactory.Create();
        var profile = await new BuyerAccountService(read, new ReviewService(read, new NoOpCacheInvalidator(), new NoOpAuditLog()))
            .GetProfileAsync(userId, CancellationToken.None);

        Assert.NotNull(profile);
        Assert.True(profile.IsBlocked);
    }

    [Fact]
    public async Task GetProfileAsync_ActiveAndUnblockedCustomer_ReportsNotBlocked()
    {
        var userId = await SeedUserAsync(UniqueEmail(), "Обычный покупатель");
        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog())).LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using (var read = TestDbContextFactory.Create())
        {
            var active = await new BuyerAccountService(read, new ReviewService(read, new NoOpCacheInvalidator(), new NoOpAuditLog()))
                .GetProfileAsync(userId, CancellationToken.None);
            Assert.False(active!.IsBlocked);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var customer = await db.Customers.SingleAsync(c => c.UserId == userId, CancellationToken.None);
            customer.Block("причина", DateTime.UtcNow);
            customer.Unblock();
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var afterUnblock = TestDbContextFactory.Create();
        var restored = await new BuyerAccountService(afterUnblock, new ReviewService(afterUnblock, new NoOpCacheInvalidator(), new NoOpAuditLog()))
            .GetProfileAsync(userId, CancellationToken.None);
        Assert.False(restored!.IsBlocked);
    }

    private static string UniqueEmail() => $"buyer-{Guid.NewGuid():N}@example.test";

    private static async Task<string> SeedUserAsync(string email, string name)
    {
        await using var db = TestDbContextFactory.Create();
        var user = new ApplicationUser { UserName = email, Email = email };
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        db.UserClaims.Add(new IdentityUserClaim<string>
        {
            UserId = user.Id, ClaimType = BuyerClaimTypes.Name, ClaimValue = name,
        });
        await db.SaveChangesAsync(CancellationToken.None);

        return user.Id;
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
