using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo reverse auctions: one open auction with three bids and one closed auction with the
/// history of the pick. Idempotent: any auction stops it.
/// </summary>
public static class AuctionSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ReverseAuctions.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var open = new ReverseAuction(
            "Автоматизация первичного отбора кандидатов",
            "Сокращение времени отбора на 50 %",
            "ООО «Ромашка»",
            now.AddDays(-4));
        open.AddBid("Glazov AI", 240_000_00, 21, "Готовы начать на следующей неделе, есть кейс в ритейле.", now.AddDays(-3));
        open.AddBid("NeuroFlow", 210_000_00, 28, "Дешевле, но нужна интеграция с текущей HR-системой.", now.AddDays(-3).AddHours(4));
        open.AddBid("DataCraft", 265_000_00, 14, "Самый короткий срок, команда из трёх инженеров.", now.AddDays(-2));

        var closed = new ReverseAuction(
            "ИИ-обработка входящих заявок",
            "Время ответа ≤ 30 минут",
            "ООО «Контур-Трейд»",
            now.AddDays(-20));
        var first = closed.AddBid("Glazov AI", 180_000_00, 21, "Есть готовый модуль обработки обращений.", now.AddDays(-19));
        closed.AddBid("TalentLab", 195_000_00, 30, "Добавим обучение сотрудников в пакет.", now.AddDays(-19).AddHours(2));
        closed.Select(first.Id, now.AddDays(-17));

        db.ReverseAuctions.AddRange(open, closed);
        await db.SaveChangesAsync(cancellationToken);
    }
}
