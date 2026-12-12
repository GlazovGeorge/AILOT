using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds demo pilots and confirmed cases once, before the executor has any: without them the cabinet
/// screens are empty and the prototype cannot be shown. Idempotent: any pilot already present stops it.
/// </summary>
public static class PilotSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Pilots.AnyAsync(cancellationToken))
        {
            await EnsureDraftPilotAsync(db, cancellationToken);
            return;
        }

        var userId = await db.Users.Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        if (userId is null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var running = new Pilot("ИИ-ассистент входящих обращений", "Снижение времени ответа на 40 %", userId, now);
        running.Start(now);
        var confirmed = new Pilot("Авторазбор заявок в CRM", "Точность маршрутизации 92 %", userId, now);
        confirmed.Start(now);
        confirmed.Confirm(now);
        confirmed.AssignTeam("mentor-1", "Аня Крылова");
        var draft = new Pilot("Чат-бот первичного отбора", "Проверка сценария", userId, now);
        db.Pilots.AddRange(running, confirmed, draft);
        db.ConfirmedCases.AddRange(
            new ConfirmedCase("Авторазбор заявок в CRM", "Точность маршрутизации 92 %", "3 недели", userId, now),
            new ConfirmedCase("ИИ-ассистент поддержки", "Время ответа −40 %", "2 недели", userId, now));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Keeps one draft pilot in the demo data: without it the payment screen has nothing to pay for.
    /// </summary>
    private static async Task EnsureDraftPilotAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        if (await db.Pilots.AnyAsync(p => p.Status == PilotStatus.Draft, cancellationToken))
        {
            return;
        }

        var userId = await db.Users.Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        if (userId is null)
        {
            return;
        }

        db.Pilots.Add(new Pilot("ИИ-отчётность для главбуха", "Закрытие месяца быстрее на 40 %", userId, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
    }
}
