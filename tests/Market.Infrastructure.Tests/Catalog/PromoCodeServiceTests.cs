using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Catalog;

public class PromoCodeServiceTests : InfrastructureTestBase
{
    private static readonly DateTime FromUtc = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ToUtc = new(2026, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CreateAsync_ValidData_CreatesNormalizedCode()
    {
        var sellerUserId = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new PromoCodeService(db, new NoOpAuditLog());

        var result = await service.CreateAsync(
            sellerUserId, new PromoCodeInput(" june-15 ", FromUtc, ToUtc, DiscountType.Percent, 15, 100, "тест"),
            sellerUserId, "Продавец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var item = await service.GetAsync(sellerUserId, result.CreatedId!.Value, CancellationToken.None);
        Assert.Equal("JUNE-15", item!.Code);
        Assert.Equal(100, item.MaxUses);
    }

    // Слово уникально в пределах продавца — у другого продавца то же слово допустимо.
    [Fact]
    public async Task CreateAsync_SameCodeTwiceForSeller_SecondRejected_OtherSellerAllowed()
    {
        var sellerA = await SeedSellerAsync();
        var sellerB = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new PromoCodeService(db, new NoOpAuditLog());
        var word = "DUP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var input = new PromoCodeInput(word, FromUtc, ToUtc, DiscountType.Percent, 5, 0, null);

        Assert.True((await service.CreateAsync(sellerA, input, sellerA, "A", CancellationToken.None)).Succeeded);
        Assert.False((await service.CreateAsync(sellerA, input, sellerA, "A", CancellationToken.None)).Succeeded);
        Assert.True((await service.CreateAsync(sellerB, input, sellerB, "B", CancellationToken.None)).Succeeded);
    }

    [Fact]
    public async Task GetAsync_CodeOfAnotherSeller_ReturnsNull()
    {
        var sellerA = await SeedSellerAsync();
        var sellerB = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new PromoCodeService(db, new NoOpAuditLog());
        var created = await service.CreateAsync(
            sellerA, new PromoCodeInput("A-ONLY", FromUtc, ToUtc, DiscountType.Percent, 5, 0, null), sellerA, "A", CancellationToken.None);

        Assert.Null(await service.GetAsync(sellerB, created.CreatedId!.Value, CancellationToken.None));
    }

    [Fact]
    public async Task FindApplicableAsync_ExpiredOrInactive_NotReturned()
    {
        var sellerUserId = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new PromoCodeService(db, new NoOpAuditLog());
        var word = "FIND-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var created = await service.CreateAsync(
            sellerUserId, new PromoCodeInput(word, FromUtc, ToUtc, DiscountType.Percent, 5, 0, null), sellerUserId, "S", CancellationToken.None);

        Assert.Single(await service.FindApplicableAsync(word.ToLowerInvariant(), FromUtc.AddDays(1), CancellationToken.None));
        Assert.Empty(await service.FindApplicableAsync(word, ToUtc.AddDays(1), CancellationToken.None));

        await service.DeactivateAsync(sellerUserId, created.CreatedId!.Value, sellerUserId, "S", CancellationToken.None);
        Assert.Empty(await service.FindApplicableAsync(word, FromUtc.AddDays(1), CancellationToken.None));
    }

    private static async Task<string> SeedSellerAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var sellerUserId = "seller-" + Guid.NewGuid().ToString("N");
        db.Sellers.Add(Seller.Register(Slug.Create("promo-code-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", sellerUserId));
        await db.SaveChangesAsync(CancellationToken.None);
        return sellerUserId;
    }
}
