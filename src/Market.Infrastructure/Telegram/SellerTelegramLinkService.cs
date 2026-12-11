using System.Security.Cryptography;
using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Telegram;

/// <inheritdoc cref="ISellerTelegramLinkService"/>
internal sealed class SellerTelegramLinkService(MarketDbContext db, IOptions<TelegramOptions> telegramOptions)
    : ISellerTelegramLinkService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);

    public async Task<SellerTelegramLinkStatus?> GetStatusAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => new { s.TelegramChatId, s.TelegramLinkCode, s.TelegramLinkCodeExpiresAtUtc })
            .FirstOrDefaultAsync(cancellationToken);

        if (seller is null)
        {
            return null;
        }

        var pendingCode = seller.TelegramLinkCodeExpiresAtUtc > DateTime.UtcNow ? seller.TelegramLinkCode : null;
        return new SellerTelegramLinkStatus(seller.TelegramChatId is not null, pendingCode, pendingCode is null ? null : seller.TelegramLinkCodeExpiresAtUtc);
    }

    public async Task<SellerTelegramLinkCode?> IssueLinkCodeAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return null;
        }

        var code = RandomNumberGenerator.GetHexString(20);
        var expiresAtUtc = DateTime.UtcNow.Add(CodeLifetime);
        seller.IssueTelegramLinkCode(code, expiresAtUtc);
        await db.SaveChangesAsync(cancellationToken);

        var botName = telegramOptions.Value.BotName;
        var deepLink = string.IsNullOrWhiteSpace(botName) ? null : $"https://t.me/{botName}?start={code}";
        return new SellerTelegramLinkCode(code, deepLink, expiresAtUtc);
    }

    public async Task UnlinkAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return;
        }

        seller.UnlinkTelegram();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ConfirmLinkAsync(string code, long chatId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var seller = await db.Sellers
            .FirstOrDefaultAsync(s => s.TelegramLinkCode == code && s.TelegramLinkCodeExpiresAtUtc > now, cancellationToken);
        if (seller is null)
        {
            return false;
        }

        seller.LinkTelegram(chatId);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
