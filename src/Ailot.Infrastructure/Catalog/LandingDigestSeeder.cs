using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo A/B experiment with the events, the digest subscribers and one sent issue. Idempotent:
/// any experiment stops it.
/// </summary>
public static class LandingDigestSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.AbExperiments.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var experiment = new AbExperiment(
            "Главная страница: заголовок о пилотах",
            "ИИ-решения с подтверждённым KPI",
            "Пилот за 3 недели: деньги вернутся, если KPI не достигнут",
            AbExperimentKind.Landing,
            now.AddDays(-14));
        db.AbExperiments.Add(experiment);
        await db.SaveChangesAsync(cancellationToken);

        var events = new List<AbEvent>();
        for (var index = 0; index < 20; index++)
        {
            events.Add(new AbEvent(experiment.Id, AbEvent.VariantA, AbEventKind.View, now.AddDays(-13).AddHours(index)));
        }

        for (var index = 0; index < 4; index++)
        {
            events.Add(new AbEvent(experiment.Id, AbEvent.VariantA, AbEventKind.Conversion, now.AddDays(-12).AddHours(index)));
        }

        for (var index = 0; index < 20; index++)
        {
            events.Add(new AbEvent(experiment.Id, AbEvent.VariantB, AbEventKind.View, now.AddDays(-13).AddHours(index)));
        }

        for (var index = 0; index < 7; index++)
        {
            events.Add(new AbEvent(experiment.Id, AbEvent.VariantB, AbEventKind.Conversion, now.AddDays(-12).AddHours(index)));
        }

        var messageExperiment = new AbExperiment(
            "Письмо подписчикам: тема",
            "Новые решения недели на AILOT",
            "Как пройти пилот и не потерять деньги",
            AbExperimentKind.Message,
            now.AddDays(-7));
        events.Add(new AbEvent(messageExperiment.Id, AbEvent.VariantA, AbEventKind.View, now.AddDays(-6)));
        events.Add(new AbEvent(messageExperiment.Id, AbEvent.VariantB, AbEventKind.View, now.AddDays(-6)));
        events.Add(new AbEvent(messageExperiment.Id, AbEvent.VariantB, AbEventKind.Conversion, now.AddDays(-5)));
        db.AbExperiments.Add(messageExperiment);
        db.AbEvents.AddRange(events);

        var active = new DigestSubscriber("buyer@baltles.demo", "Производство и логистика", now.AddDays(-30));
        var activeRetail = new DigestSubscriber("buyer@torgset.demo", "Ритейл и e-commerce", now.AddDays(-20));
        var inactive = new DigestSubscriber("old@demo.ru", "Производство и логистика", now.AddDays(-40));
        inactive.Unsubscribe(now.AddDays(-10));
        db.DigestSubscribers.AddRange(active, activeRetail, inactive);
        db.DigestIssues.Add(new DigestIssue(
            "Дайджест: Ритейл и e-commerce",
            "Ритейл и e-commerce",
            "Новые решения отрасли и подтверждённые кейсы: прогноз спроса, возвраты и ИИ-ассистент входящих. Подробности в каталоге.",
            2,
            now.AddDays(-15)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
