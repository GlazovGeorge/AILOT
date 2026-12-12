using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo chat threads with the history and the operator inbox with the requests from four
/// channels and one reply. Idempotent: any thread stops it.
/// </summary>
public static class MessagingSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ChatThreads.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var support = new ChatThread(
            "Пилот: ИИ-ассистент поддержки",
            "ООО «Ромашка»",
            "Glazov AI",
            null,
            now.AddDays(-4));
        db.ChatThreads.Add(support);
        await db.SaveChangesAsync(cancellationToken);
        db.ChatMessages.AddRange(
            new ChatMessage(support.Id, "ООО «Ромашка»", "Здравствуйте! Когда сможете подключить выгрузку тикетов за прошлый месяц?", null, now.AddDays(-4).AddHours(1)),
            new ChatMessage(support.Id, "Glazov AI", "Добрый день! Выгрузку сделаем завтра, нужен доступ к API поддержки.", null, now.AddDays(-4).AddHours(2)),
            new ChatMessage(support.Id, "ООО «Ромашка»", "Доступ выдали, логин и инструкцию приложили.", "support-access.pdf", now.AddDays(-4).AddHours(3)),
            new ChatMessage(support.Id, "Glazov AI", "Получили, спасибо. Завтра пришлём первый отчёт по KPI.", null, now.AddDays(-3)));

        var quality = new ChatThread(
            "Пилот: контроль качества на линии",
            "ООО «Балтлес»",
            "DataCraft",
            null,
            now.AddDays(-2));
        db.ChatThreads.Add(quality);
        await db.SaveChangesAsync(cancellationToken);
        db.ChatMessages.AddRange(
            new ChatMessage(quality.Id, "ООО «Балтлес»", "С какого числа можно начинать замер брака?", null, now.AddDays(-2).AddHours(1)),
            new ChatMessage(quality.Id, "DataCraft", "С понедельника, если камеры будут подключены к пятнице.", null, now.AddDays(-2).AddHours(2)),
            new ChatMessage(quality.Id, "ООО «Балтлес»", "План подключения приложили, ждём подтверждения.", "line-plan.xlsx", now.AddDays(-1)));

        db.InboxItems.AddRange(
            new InboxItem(InboxChannel.Chat, "ООО «Ромашка»", "Вопрос по выгрузке тикетов", "Подскажите, пришли ли данные за прошлый месяц?", now.AddDays(-3).AddHours(4)),
            new InboxItem(InboxChannel.Email, "buyer@baltles.demo", "Счёт на пилот", "Пришлите счёт на 320 000 ₽ для бухгалтерии.", now.AddDays(-2)),
            new InboxItem(InboxChannel.Telegram, "@sokolov_partner", "Партнёрская ссылка", "Куда приходит комиссия по партнёрской ссылке?", now.AddDays(-1)),
            new InboxItem(InboxChannel.Partner, "Партнёр «Юг»", "Новый лид", "Передаю лид: ООО «ЮгПром», нужен контроль качества на линии.", now.AddHours(-5)));
        await db.SaveChangesAsync(cancellationToken);

        var firstItem = await db.InboxItems.OrderBy(item => item.CreatedAtUtc).FirstAsync(cancellationToken);
        firstItem.Assign("Оператор площадки", now.AddDays(-3));
        db.InboxReplies.Add(new InboxReply(firstItem.Id, "Оператор площадки", "Данные пришли, отчёт по KPI будет завтра. Спасибо за ожидание.", now.AddDays(-3)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
