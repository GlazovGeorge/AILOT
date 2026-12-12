using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo assembled team: several executors under one contract with a lead. Idempotent: any team
/// stops it.
/// </summary>
public static class TeamSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.TeamAssemblies.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var team = new TeamAssembly("Внедрение ИИ-контроля качества на линии", now.AddDays(-6));
        team.Assemble(
            "DataCraft",
            [
                ("Glazov AI", "интеграция с производственной системой"),
                ("NeuroFlow", "модель прогноза брака"),
                ("TalentLab", "обучение сотрудников линии"),
            ],
            now.AddDays(-6));

        db.TeamAssemblies.Add(team);
        await db.SaveChangesAsync(cancellationToken);
    }
}
