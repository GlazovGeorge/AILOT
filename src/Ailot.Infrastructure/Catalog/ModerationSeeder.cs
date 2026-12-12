using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo moderation queue: solution cards and reviews with and without risky claims, so the
/// model hint and the decision of the moderator can be shown. Idempotent: any item stops it.
/// </summary>
public static class ModerationSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ModerationItems.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.ModerationItems.AddRange(
            new ModerationItem(
                ModerationItemKind.ProductCard,
                "ИИ-прогноз спроса для склада",
                "Модуль гарантированно снижает потери склада на 100 % и работает без рисков — установка за один день.",
                now.AddHours(-10)),
            new ModerationItem(
                ModerationItemKind.Review,
                "Отзыв о внедрении ИИ-ассистента",
                "Внедрили за две недели, команда отвечала оперативно. Ответы стали быстрее, сотрудники довольны.",
                now.AddHours(-8)),
            new ModerationItem(
                ModerationItemKind.Question,
                "Вопрос по прогнозу спроса",
                "Здравствуйте! Подскажите цену и сроки внедрения. Мой телефон +7 999 123-45-67, звоните.",
                now.AddHours(-6)),
            new ModerationItem(
                ModerationItemKind.Review,
                "Отзыв с рекламой",
                "Это лучший в мире продукт, работает без рисков и бесплатно навсегда! Подробности: https://example.com/promo",
                now.AddHours(-4)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
