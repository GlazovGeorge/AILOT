using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Customers;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Referrals;
using Market.Infrastructure.Reviews;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Referrals;

public class ReferralServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task CreateAsync_IssuesRandomLowercaseCodeOfTwentyCharacters()
    {
        var (id, code) = await CreateProgramAsync();

        Assert.True(id > 0);
        Assert.Equal(20, code.Length);
        Assert.All(code, c => Assert.True(c is >= 'a' and <= 'z' or >= '0' and <= '9'));
    }

    [Fact]
    public async Task RecordVisitAsync_OpenProgram_StoresHashedVisitWithoutAddress()
    {
        var (id, code) = await CreateProgramAsync();

        await using var db = TestDbContextFactory.Create();
        var accepted = await new ReferralService(db, new NoOpAuditLog())
            .RecordVisitAsync(code, "203.0.113.7", CancellationToken.None);

        Assert.NotNull(accepted);
        Assert.Equal(code, accepted!.Code);
        var visit = await db.ReferralVisits.AsNoTracking().SingleAsync(v => v.ReferralProgramId == id, CancellationToken.None);
        Assert.Equal(ReferralVisit.VisitorHashLength, visit.VisitorHash.Length);
        Assert.DoesNotContain("203", visit.VisitorHash);
    }

    [Fact]
    public async Task RecordVisitAsync_UnknownOrInactive_WritesNothing()
    {
        var (id, code) = await CreateProgramAsync();
        await using (var admin = TestDbContextFactory.Create())
        {
            Assert.True((await new ReferralService(admin, new NoOpAuditLog())
                .DeactivateAsync(id, "owner-1", "Владелец", CancellationToken.None)).Succeeded);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new ReferralService(db, new NoOpAuditLog());

        Assert.Null(await service.RecordVisitAsync(code, "203.0.113.7", CancellationToken.None));
        Assert.Null(await service.RecordVisitAsync("nosuchcode00000000000", "203.0.113.7", CancellationToken.None));
        Assert.Equal(0, await db.ReferralVisits.CountAsync(v => v.ReferralProgramId == id, CancellationToken.None));
    }

    [Fact]
    public async Task Statistics_CountVisitsUniqueBuyersAndSellers()
    {
        var (id, code) = await CreateProgramAsync();
        await using (var db = TestDbContextFactory.Create())
        {
            var tracker = new ReferralService(db, new NoOpAuditLog());
            await tracker.RecordVisitAsync(code, "198.51.100.1", CancellationToken.None);
            await tracker.RecordVisitAsync(code, "198.51.100.1", CancellationToken.None);
            await tracker.RecordVisitAsync(code, "198.51.100.2", CancellationToken.None);

            var customer = new Customer("Привлечённый покупатель", null, null, null);
            customer.AttributeReferral(id);
            db.Customers.Add(customer);
            var seller = Seller.Register(Slug.Create("referral-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "user-" + Guid.NewGuid().ToString("N"));
            seller.AttributeReferral(id);
            db.Sellers.Add(seller);
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var read = TestDbContextFactory.Create();
        var item = await new ReferralService(read, new NoOpAuditLog()).GetAsync(id, CancellationToken.None);

        Assert.NotNull(item);
        Assert.Equal(3, item!.Visits);
        Assert.Equal(2, item.UniqueVisitors);
        Assert.Equal(1, item.BuyerRegistrations);
        Assert.Equal(1, item.SellerApplications);
    }

    [Fact]
    public async Task ReissueCodeAsync_OldCodeStopsWorking()
    {
        var (id, oldCode) = await CreateProgramAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ReferralService(db, new NoOpAuditLog());
        Assert.True((await service.ReissueCodeAsync(id, "owner-1", "Владелец", CancellationToken.None)).Succeeded);

        var item = await service.GetAsync(id, CancellationToken.None);
        Assert.NotEqual(oldCode, item!.Code);
        Assert.Null(await service.RecordVisitAsync(oldCode, "203.0.113.9", CancellationToken.None));
        Assert.Null(await service.ResolveProgramIdAsync(oldCode, CancellationToken.None));
        Assert.Equal(id, await service.ResolveProgramIdAsync(item.Code, CancellationToken.None));
    }

    [Fact]
    public async Task LinkOrCreateCustomerAsync_ReferralClaim_AttributesOnceOnly()
    {
        var (firstId, _) = await CreateProgramAsync();
        var (secondId, _) = await CreateProgramAsync();
        var email = $"referral-{Guid.NewGuid():N}@example.test";
        var userId = await SeedUserWithReferralAsync(email, firstId);

        await using (var db = TestDbContextFactory.Create())
        {
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()))
                .LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        // Повторная привязка с отметкой другой программы — регистрация не перезасчитывается.
        await using (var db = TestDbContextFactory.Create())
        {
            var claim = await db.UserClaims.SingleAsync(c => c.UserId == userId && c.ClaimType == BuyerClaimTypes.ReferralProgram, CancellationToken.None);
            claim.ClaimValue = secondId.ToString();
            await db.SaveChangesAsync(CancellationToken.None);
            await new BuyerAccountService(db, new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog()))
                .LinkOrCreateCustomerAsync(userId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var customer = await verify.Customers.AsNoTracking().SingleAsync(c => c.UserId == userId, CancellationToken.None);
        Assert.Equal(firstId, customer.ReferralProgramId);
    }

    private static async Task<(int Id, string Code)> CreateProgramAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ReferralService(db, new NoOpAuditLog());
        var result = await service.CreateAsync(
            new ReferralProgramInput("Программа " + Guid.NewGuid().ToString("N")[..6], 30, null, null, null),
            "owner-1", "Владелец", CancellationToken.None);
        Assert.True(result.Succeeded);
        var item = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        return (item!.Id, item.Code);
    }

    private static async Task<string> SeedUserWithReferralAsync(string email, int programId)
    {
        await using var db = TestDbContextFactory.Create();
        var user = new ApplicationUser { UserName = email, Email = email };
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        db.UserClaims.Add(new IdentityUserClaim<string> { UserId = user.Id, ClaimType = BuyerClaimTypes.Name, ClaimValue = "Привлечённый" });
        db.UserClaims.Add(new IdentityUserClaim<string> { UserId = user.Id, ClaimType = BuyerClaimTypes.ReferralProgram, ClaimValue = programId.ToString() });
        await db.SaveChangesAsync(CancellationToken.None);
        return user.Id;
    }

    // Та же копия, что в других тестовых файлах — своя реализация в каждом, не общий класс.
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
