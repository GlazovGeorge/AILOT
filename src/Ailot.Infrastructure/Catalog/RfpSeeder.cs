using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo RFP: a task sent to two executors with two commercial proposals to compare. Idempotent:
/// any request stops it.
/// </summary>
public static class RfpSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.RfpRequests.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var request = new RfpRequest(
            "Внедрение ИИ-контроля качества на линии",
            "Доля брака ≤ 1 %",
            "ООО «Балтлес»",
            now.AddDays(-4));
        request.Send(["Glazov AI", "DataCraft"], now.AddDays(-3));
        request.AddProposal("Glazov AI", 220_000_00, 21, "Есть кейс на производстве, начнём с пилотной линии.", now.AddDays(-2));
        request.AddProposal("DataCraft", 205_000_00, 28, "Дешевле, но нужен доступ к камерам и историческим данным брака.", now.AddDays(-1));

        db.RfpRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
    }
}
