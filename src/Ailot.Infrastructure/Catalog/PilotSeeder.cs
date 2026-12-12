using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds demo pilots and confirmed cases once, before the executor has any: without them the cabinet
/// screens are empty and the prototype cannot be shown. Idempotent: any pilot already present stops it.
/// </summary>
public static class PilotSeeder
{
    /// <summary>
    /// Executor id used when the fresh database has no signed-up user yet: the pilots and the cases are the
    /// demo content of the prototype and must be visible before anybody registers.
    /// </summary>
    private const string DemoExecutorUserId = "demo-executor";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        if (await db.Pilots.AnyAsync(cancellationToken))
        {
            await EnsureDraftPilotAsync(db, cancellationToken);
            await EnsureWarrantyAsync(db, configuration, cancellationToken);
            await EnsureTaskDraftAsync(db, cancellationToken);
            return;
        }

        var userId = await ResolveExecutorAsync(db, cancellationToken);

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
        await EnsureWarrantyAsync(db, configuration, cancellationToken);
        await EnsureTaskDraftAsync(db, cancellationToken);
    }

    /// <summary>
    /// Gives the confirmed pilots the warranty window from the platform settings: during the window
    /// the executor has to bring the result to the agreed KPI.
    /// </summary>
    private static async Task EnsureWarrantyAsync(
        AilotDbContext db,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        var warrantyDays = configuration.GetValue("Platform:WarrantyDays", 30);
        if (warrantyDays <= 0)
        {
            return;
        }

        var confirmed = await db.Pilots
            .Where(p => p.Status == PilotStatus.Confirmed && p.WarrantyEndsAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var pilot in confirmed)
        {
            pilot.StartWarranty(warrantyDays, pilot.CustomerConfirmedAtUtc ?? pilot.UpdatedAtUtc);
        }

        if (confirmed.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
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

        var userId = await ResolveExecutorAsync(db, cancellationToken);
        db.Pilots.Add(new Pilot("ИИ-отчётность для главбуха", "Закрытие месяца быстрее на 40 %", userId, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Keeps one demo task draft in the data: the matching, the estimate and the TZ screens need a brief to
    /// show before the visitor creates their own.
    /// </summary>
    private static async Task EnsureTaskDraftAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        if (await db.TaskDrafts.AnyAsync(cancellationToken))
        {
            return;
        }

        db.TaskDrafts.Add(new TaskDraft(
            "Сократить время ответа клиенту",
            "Долгий первый ответ на заявку\nМенеджеры перегружены ручными ответами",
            "ИИ-ассистент первой линии с передачей сложных обращений оператору",
            "Ответ в 3 раза быстрее",
            null,
            DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// First signed-up user as the executor, or the demo executor id on a fresh database.
    /// </summary>
    private static async Task<string> ResolveExecutorAsync(AilotDbContext db, CancellationToken cancellationToken)
    {
        var userId = await db.Users.Select(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        return userId ?? DemoExecutorUserId;
    }
}
