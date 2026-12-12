using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo installment plan of the running pilot: six monthly payments after the down payment,
/// the first two are already paid. Idempotent: any plan stops it.
/// </summary>
public static class InstallmentSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.InstallmentPlans.AnyAsync(cancellationToken))
        {
            return;
        }

        var escrow = await db.Escrows
            .Where(e => e.Status == EscrowStatus.Held && e.PilotId != null)
            .OrderBy(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (escrow?.PilotId is null)
        {
            return;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var partner = configuration.GetValue("Platform:Payments:InstallmentPartner", "Демо-Банк");
        var months = configuration.GetValue("Platform:Payments:InstallmentMonths", 6);
        var downPercent = configuration.GetValue("Platform:Payments:InstallmentDownPaymentPercent", 30);

        var now = DateTime.UtcNow;
        var plan = new InstallmentPlan(escrow.PilotId.Value, escrow.AmountKopecks, downPercent, months, partner, now.AddDays(-11));
        plan.PayNext(now.AddDays(-11));
        plan.PayNext(now.AddDays(-4));

        db.InstallmentPlans.Add(plan);
        await db.SaveChangesAsync(cancellationToken);
    }
}
