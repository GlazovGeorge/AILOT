using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo API client with the webhook subscription and the CRM connectors with the sync log.
/// Idempotent: any API client stops it.
/// </summary>
public static class IntegrationsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ApiClients.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var client = new ApiClient("Glazov AI", "Glazov AI", now.AddDays(-30));
        db.ApiClients.Add(client);
        await db.SaveChangesAsync(cancellationToken);

        var subscription = new WebhookSubscription(
            client.Id,
            "https://glazov-ai.demo/webhooks/ailot",
            "lead.created, pilot.status_changed, document.signed",
            now.AddDays(-30));
        db.WebhookSubscriptions.Add(subscription);
        await db.SaveChangesAsync(cancellationToken);

        db.WebhookDeliveries.Add(new WebhookDelivery(
            subscription.Id,
            "pilot.status_changed",
            "{\"event\":\"pilot.status_changed\",\"pilot\":\"Чат-бот первичного отбора\",\"status\":\"Running\"}",
            "доставлено (демо)",
            now.AddDays(-2)));
        await db.SaveChangesAsync(cancellationToken);

        var bitrix = new CrmConnection(CrmProvider.Bitrix24, "Битрикс24 · Glazov AI", now.AddDays(-40));
        bitrix.Connect(now.AddDays(-40));
        bitrix.MarkSynced(now.AddDays(-1));
        var amo = new CrmConnection(CrmProvider.AmoCrm, "amoCRM · Партнёр «Юг»", now.AddDays(-20));
        var oneC = new CrmConnection(CrmProvider.OneC, "1С · ООО «Ромашка»", now.AddDays(-10));
        db.CrmConnections.AddRange(bitrix, amo, oneC);
        await db.SaveChangesAsync(cancellationToken);
        db.CrmSyncLogs.Add(new CrmSyncLog(bitrix.Id, "Передано 3 лида, получено 2 статуса сделок.", 5, now.AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
