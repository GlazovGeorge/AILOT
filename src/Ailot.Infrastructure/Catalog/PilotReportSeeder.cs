using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Publishes the post-pilot reports of the already confirmed demo pilots: every confirmed pilot gets
/// its report and a confirmed case. Idempotent: the publisher skips pilots that already have a report.
/// </summary>
public static class PilotReportSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var confirmed = await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Confirmed)
            .ToListAsync(cancellationToken);
        if (confirmed.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var pilot in confirmed)
        {
            await PilotReportPublisher.PublishAsync(db, pilot, now, cancellationToken);
        }

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
