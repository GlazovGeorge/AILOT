using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo registry of bad actors: two active records (one with the answer of the subject) and
/// one removed record. Idempotent: any record stops it.
/// </summary>
public static class RegistrySeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.RegistryRecords.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var missedDeadlines = new RegistryRecord(
            RegistrySubjectKind.Executor,
            "ООО «Сигма-Аналитика»",
            "Систематические срывы сроков пилотов: 3 из 5 пилотов просрочены, деньги возвращены из эскроу.",
            6,
            now.AddMonths(-3));

        var rejectedAcceptance = new RegistryRecord(
            RegistrySubjectKind.Customer,
            "ИП Кузнецов А. С.",
            "Отказ от приёмки результата без оснований и попытка провести оплату мимо эскроу.",
            6,
            now.AddMonths(-5));
        rejectedAcceptance.Respond(
            "Считаю претензию необоснованной: протокол замера KPI не подписан исполнителем, пилот шёл с просрочкой.",
            now.AddMonths(-4));

        var removed = new RegistryRecord(
            RegistrySubjectKind.Executor,
            "Студия «Вектор»",
            "Нарушение правил обработки данных при демо-прогоне.",
            6,
            now.AddMonths(-14));
        removed.Remove("Запись снята после исправления нарушений и истечения срока.", now.AddMonths(-8));

        db.RegistryRecords.AddRange(missedDeadlines, rejectedAcceptance, removed);
        await db.SaveChangesAsync(cancellationToken);
    }
}
