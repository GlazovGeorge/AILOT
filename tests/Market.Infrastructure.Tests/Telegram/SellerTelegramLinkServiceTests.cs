using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Telegram;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Telegram;

public class SellerTelegramLinkServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task IssueLinkCodeAsync_KnownSeller_ReturnsCodeWithDeepLink()
    {
        var userId = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions { BotName = "market_test_bot" }));

        var code = await service.IssueLinkCodeAsync(userId, CancellationToken.None);

        Assert.NotNull(code);
        Assert.Equal($"https://t.me/market_test_bot?start={code!.Code}", code.DeepLink);
        Assert.True(code.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task IssueLinkCodeAsync_NoBotNameConfigured_ReturnsNullDeepLink()
    {
        var userId = await SeedSellerAsync();
        await using var db = TestDbContextFactory.Create();
        var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));

        var code = await service.IssueLinkCodeAsync(userId, CancellationToken.None);

        Assert.NotNull(code);
        Assert.Null(code!.DeepLink);
    }

    [Fact]
    public async Task ConfirmLinkAsync_ValidCode_LinksSellerAndClearsCode()
    {
        var userId = await SeedSellerAsync();
        // Случайный, не постоянный — TelegramChatId уникален, а тестовая база не очищается
        // между прогонами.
        var chatId = Random.Shared.NextInt64(100_000_000, 999_999_999);
        string code;
        await using (var db = TestDbContextFactory.Create())
        {
            var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));
            code = (await service.IssueLinkCodeAsync(userId, CancellationToken.None))!.Code;
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));
            var linked = await service.ConfirmLinkAsync(code, chatId, CancellationToken.None);
            Assert.True(linked);
        }

        await using var verify = TestDbContextFactory.Create();
        var seller = await verify.Sellers.AsNoTracking().SingleAsync(s => s.UserId == userId, CancellationToken.None);
        Assert.Equal(chatId, seller.TelegramChatId);
        Assert.Null(seller.TelegramLinkCode);
    }

    [Fact]
    public async Task ConfirmLinkAsync_UnknownCode_ReturnsFalseAndLinksNoOne()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));

        var linked = await service.ConfirmLinkAsync("nonexistent-code", 1, CancellationToken.None);

        Assert.False(linked);
    }

    [Fact]
    public async Task ConfirmLinkAsync_ExpiredCode_ReturnsFalse()
    {
        var userId = await SeedSellerAsync();
        // Случайный, не постоянный — TelegramLinkCode уникален, а тестовая база не очищается
        // между прогонами.
        var code = "expired-code-" + Guid.NewGuid().ToString("N");
        await using (var setup = TestDbContextFactory.Create())
        {
            var seller = await setup.Sellers.FirstAsync(s => s.UserId == userId);
            seller.IssueTelegramLinkCode(code, DateTime.UtcNow.AddMinutes(-1));
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));

        var linked = await service.ConfirmLinkAsync(code, 1, CancellationToken.None);

        Assert.False(linked);
    }

    [Fact]
    public async Task UnlinkAsync_LinkedSeller_ClearsChatId()
    {
        var userId = await SeedSellerAsync();
        await using (var setup = TestDbContextFactory.Create())
        {
            var sellerToLink = await setup.Sellers.FirstAsync(s => s.UserId == userId);
            sellerToLink.LinkTelegram(Random.Shared.NextInt64(100_000_000, 999_999_999));
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));
            await service.UnlinkAsync(userId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var seller = await verify.Sellers.AsNoTracking().SingleAsync(s => s.UserId == userId, CancellationToken.None);
        Assert.Null(seller.TelegramChatId);
    }

    [Fact]
    public async Task GetStatusAsync_LinkedSeller_ReportsLinkedTrue()
    {
        var userId = await SeedSellerAsync();
        await using (var setup = TestDbContextFactory.Create())
        {
            var seller = await setup.Sellers.FirstAsync(s => s.UserId == userId);
            seller.LinkTelegram(Random.Shared.NextInt64(100_000_000, 999_999_999));
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new SellerTelegramLinkService(db, Options.Create(new TelegramOptions()));

        var status = await service.GetStatusAsync(userId, CancellationToken.None);

        Assert.NotNull(status);
        Assert.True(status!.Linked);
        Assert.Null(status.PendingCode);
    }

    private static async Task<string> SeedSellerAsync()
    {
        var email = $"telegram-seller-{Guid.NewGuid():N}@example.test";
        await using var db = TestDbContextFactory.Create();
        var user = new ApplicationUser { UserName = email, Email = email };
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        var seller = Seller.Register(Slug.Create("telegram-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", user.Id);
        seller.Approve();
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(CancellationToken.None);

        return user.Id;
    }
}
