using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo video meetings and the Telegram bot subscribers with the dialog history. Idempotent:
/// any meeting stops it.
/// </summary>
public static class ChannelsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.VideoMeetings.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var scheduled = new VideoMeeting(
            "Демо решения для ООО «Ромашка»",
            "Пилот: ИИ-ассистент поддержки",
            "ООО «Ромашка», Glazov AI",
            now.AddDays(2).Date.AddHours(15),
            "https://meet.ailot.demo/demo-romashka",
            now.AddDays(-3));
        var completed = new VideoMeeting(
            "Разбор KPI с ООО «Балтлес»",
            "Пилот: контроль качества на линии",
            "ООО «Балтлес», DataCraft",
            now.AddDays(-5).Date.AddHours(12),
            "https://meet.ailot.demo/kpi-baltles",
            now.AddDays(-7));
        completed.Complete("https://rec.ailot.demo/kpi-baltles", now.AddDays(-5));
        db.VideoMeetings.AddRange(scheduled, completed);
        await db.SaveChangesAsync(cancellationToken);

        var buyer = new BotSubscriber("ООО «Ромашка»", "1001", now.AddDays(-20));
        var partner = new BotSubscriber("Партнёр «Юг»", "1002", now.AddDays(-10));
        db.BotSubscribers.AddRange(buyer, partner);
        await db.SaveChangesAsync(cancellationToken);

        db.BotMessages.AddRange(
            new BotMessage(buyer.Id, BotMessageDirection.Incoming, "статус", now.AddDays(-2)),
            new BotMessage(buyer.Id, BotMessageDirection.Outgoing, "Пилот «Чат-бот первичного отбора»: идёт. Обновления приходят в этот чат.", now.AddDays(-2)),
            new BotMessage(partner.Id, BotMessageDirection.Incoming, "каталог", now.AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
