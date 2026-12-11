using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Orders;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Orders;

public class OrderNotificationServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task NotifyAsync_TwoSellerCheckout_SendsSellerBuyerAndOwnerCopies()
    {
        var (reference, sellerAEmail, sellerBEmail) = await SeedTwoSellerCheckoutAsync();
        const string ownerEmail = "owner@example.test";
        var sender = new RecordingEmailSender();

        await using var db = TestDbContextFactory.Create();
        var service = new OrderNotificationService(
            db, sender, new RecordingTelegramNotifier(),
            Options.Create(new OrderNotificationOptions { OwnerEmail = ownerEmail }),
            NullLogger<OrderNotificationService>.Instance);

        await service.NotifyAsync(reference, "https://example.test/checkout/done/" + reference, CancellationToken.None);

        // Два продавца (каждому — только письмо о своём заказе) + две копии владельцу (по одной
        // на заказ) + одно письмо покупателю на всё оформление = пять писем.
        Assert.Equal(5, sender.Sent.Count);
        Assert.Equal(2, sender.Sent.Count(m => m.To == sellerAEmail || m.To == sellerBEmail));
        Assert.Equal(2, sender.Sent.Count(m => m.To == ownerEmail));
        var buyer = Assert.Single(sender.Sent, m => m.To == "buyer@example.test");
        Assert.Contains("ЗК-", buyer.Subject);

        Assert.All(sender.Sent.Where(m => m.To != "buyer@example.test"), m => Assert.Contains("ЗК-", m.Subject));
    }

    [Fact]
    public async Task NotifyAsync_SendFails_DoesNotThrowAndOrdersStayIntact()
    {
        var (reference, _, _) = await SeedTwoSellerCheckoutAsync();
        var sender = new RecordingEmailSender { AlwaysFail = true };

        await using var db = TestDbContextFactory.Create();
        var service = new OrderNotificationService(
            db, sender, new RecordingTelegramNotifier(), Options.Create(new OrderNotificationOptions()),
            NullLogger<OrderNotificationService>.Instance);

        // Не должно бросать — неудача отправки не отменяет и не портит уже созданный заказ,
        // которого этот метод даже не пишет, только читает.
        await service.NotifyAsync(reference, "https://example.test/checkout/done/" + reference, CancellationToken.None);

        await using var verify = TestDbContextFactory.Create();
        var count = await verify.Orders.AsNoTracking().CountAsync(o => o.CheckoutReference == reference, CancellationToken.None);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task NotifyAsync_SellerWithTelegramLinked_SendsTelegramMessageOnlyToThatSeller()
    {
        var (reference, sellerAEmail, sellerBEmail) = await SeedTwoSellerCheckoutAsync();
        // Случайный, не постоянный: TelegramChatId уникален, а тестовая база не очищается
        // между прогонами — постоянное значение рано или поздно столкнётся с оставшейся
        // строкой прошлого запуска.
        var linkedChatId = Random.Shared.NextInt64(100_000_000, 999_999_999);

        await using (var setup = TestDbContextFactory.Create())
        {
            var userAId = await setup.Users.Where(u => u.Email == sellerAEmail).Select(u => u.Id).FirstAsync();
            var sellerA = await setup.Sellers.FirstAsync(s => s.UserId == userAId);
            sellerA.LinkTelegram(linkedChatId);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        var telegram = new RecordingTelegramNotifier();
        await using var db = TestDbContextFactory.Create();
        var service = new OrderNotificationService(
            db, new RecordingEmailSender(), telegram, Options.Create(new OrderNotificationOptions()),
            NullLogger<OrderNotificationService>.Instance);

        await service.NotifyAsync(reference, "https://example.test/checkout/done/" + reference, CancellationToken.None);

        var sent = Assert.Single(telegram.Sent);
        Assert.Equal(linkedChatId, sent.ChatId);
        Assert.Contains("ЗК-", sent.Text);
        Assert.Contains("/cabinet/orders/", sent.Text);
        Assert.DoesNotContain("buyer@example.test", sent.Text);
    }

    private static async Task<(Guid Reference, string SellerAEmail, string SellerBEmail)> SeedTwoSellerCheckoutAsync()
    {
        var reference = Guid.NewGuid();
        var sellerAEmail = "seller-a-" + Guid.NewGuid().ToString("N") + "@example.test";
        var sellerBEmail = "seller-b-" + Guid.NewGuid().ToString("N") + "@example.test";

        await using var setup = TestDbContextFactory.Create();

        var userA = new ApplicationUser { UserName = sellerAEmail, Email = sellerAEmail };
        var userB = new ApplicationUser { UserName = sellerBEmail, Email = sellerBEmail };
        setup.Users.AddRange(userA, userB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var sellerA = Seller.Register(
            Slug.Create("notif-seller-a-" + Guid.NewGuid().ToString("N")), "Продавец А", "Описание", userA.Id);
        sellerA.Approve();
        var sellerB = Seller.Register(
            Slug.Create("notif-seller-b-" + Guid.NewGuid().ToString("N")), "Продавец Б", "Описание", userB.Id);
        sellerB.Approve();
        setup.Sellers.AddRange(sellerA, sellerB);
        await setup.SaveChangesAsync(CancellationToken.None);

        var consentAcceptedAtUtc = DateTime.UtcNow;

        // Каждому заказу — свой экземпляр контактов, не общий: Order.Contact владеемый (OwnsOne)
        // и не даёт перепривязать себя к другому заказу.
        var orderA = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerA.Id,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), consentAcceptedAtUtc);
        orderA.AddLine(null, null, "Товар А", string.Empty, "SKU-A", 10000, 1);
        var orderB = new Order(
            "ЗК-" + Random.Shared.Next(100000, 999999), reference, sellerB.Id,
            new CustomerContact("Покупатель", "+70000000000", "buyer@example.test", string.Empty), consentAcceptedAtUtc);
        orderB.AddLine(null, null, "Товар Б", string.Empty, "SKU-B", 25000, 1);
        setup.Orders.AddRange(orderA, orderB);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (reference, sellerAEmail, sellerBEmail);
    }

    private sealed class RecordingEmailSender : Market.Application.IEmailSender
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = [];

        public bool AlwaysFail { get; set; }

        public Task<bool> SendAsync(string toAddress, string subject, string bodyHtml, CancellationToken cancellationToken)
        {
            Sent.Add((toAddress, subject, bodyHtml));
            return Task.FromResult(!AlwaysFail);
        }
    }

    private sealed class RecordingTelegramNotifier : Market.Application.ITelegramNotifier
    {
        public List<(long ChatId, string Text)> Sent { get; } = [];

        public Task<bool> SendAsync(long chatId, string text, CancellationToken cancellationToken)
        {
            Sent.Add((chatId, text));
            return Task.FromResult(true);
        }
    }
}
