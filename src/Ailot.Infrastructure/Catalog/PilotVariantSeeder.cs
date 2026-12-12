using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds two measured variants for every running and confirmed pilot: the A/B pilot screen needs a
/// real comparison out of the box. Idempotent: any variant stops it.
/// </summary>
public static class PilotVariantSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.PilotVariants.AnyAsync(cancellationToken))
        {
            return;
        }

        var pilots = await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Running || pilot.Status == PilotStatus.Confirmed)
            .OrderBy(pilot => pilot.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        if (pilots.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var variants = new List<PilotVariant>();
        foreach (var pilot in pilots)
        {
            variants.Add(new PilotVariant(
                pilot.Id,
                "A",
                "Текущий сценарий: ответ по согласованному скрипту",
                92.4m,
                1240,
                now.AddDays(-7)));
            variants.Add(new PilotVariant(
                pilot.Id,
                "B",
                "Экспериментальный сценарий: свободный ответ с подсказками модели",
                87.9m,
                1180,
                now.AddDays(-7)));
        }

        db.PilotVariants.AddRange(variants);
        await db.SaveChangesAsync(cancellationToken);
    }
}
