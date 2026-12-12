using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo regional operators with their own funnels: two partners of different regions with
/// three deals each. Idempotent: any operator stops it.
/// </summary>
public static class OperatorSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.RegionalOperators.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var north = new RegionalOperator(
            "Партнёр «Север»",
            "Москва и Санкт-Петербург",
            "Видит сделки своего региона\nНазначает демо и интервью\nГотовит коммерческое предложение, договор подписывает платформа",
            now.AddDays(-60));
        var south = new RegionalOperator(
            "Партнёр «Юг»",
            "Краснодар и Ростов-на-Дону",
            "Видит сделки своего региона\nНазначает демо и интервью\nГотовит коммерческое предложение, договор подписывает платформа",
            now.AddDays(-45));

        db.RegionalOperators.AddRange(north, south);
        await db.SaveChangesAsync(cancellationToken);

        db.OperatorDeals.AddRange(
            new OperatorDeal(north.Id, "ИИ-ассистент для клиники", "ООО «МедЛайн»", 240_000_00, "КП отправлено", now.AddDays(-10)),
            new OperatorDeal(north.Id, "Прогноз спроса для склада", "ООО «Северный склад»", 180_000_00, "Пилот идёт", now.AddDays(-6)),
            new OperatorDeal(north.Id, "ИИ-разбор заявок в банке", "АО «Банк Столица»", 420_000_00, "Квалификация", now.AddDays(-2)),
            new OperatorDeal(south.Id, "ИИ-контроль качества на линии", "ООО «ЮгПром»", 320_000_00, "Пилот идёт", now.AddDays(-8)),
            new OperatorDeal(south.Id, "Чат-бот для ритейла", "ООО «ТоргСеть Юг»", 150_000_00, "КП отправлено", now.AddDays(-4)),
            new OperatorDeal(south.Id, "Авторазбор обращений", "ИП Ковалёв", 96_000_00, "Новый лид", now.AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
