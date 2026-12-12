using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo push subscription of the PWA and one push message. Idempotent: any subscription stops it.
/// </summary>
public static class MobileSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.PwaPushSubscriptions.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var subscription = new PwaPushSubscription(
            "/pwa/push/demo-device-01",
            "pilot-status, documents",
            now.AddDays(-4));
        db.PwaPushSubscriptions.Add(subscription);
        await db.SaveChangesAsync(cancellationToken);
        db.PwaPushMessages.Add(new PwaPushMessage(
            subscription.Id,
            "Статус пилота",
            "«Чат-бот первичного отбора»: идёт. Отчёт по KPI появится в приложении.",
            now.AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
