using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo fraud register: two suspicious signals for the operator to review. The scanner adds
/// the payment anomaly of the current data on the first run of the screen. Idempotent: any signal stops
/// the seeding.
/// </summary>
public static class FraudSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.FraudSignals.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.FraudSignals.AddRange(
            new FraudSignal(
                FraudSignalKind.AccountDuplicate,
                "DataCraft",
                85,
                "Демонстрационный сигнал: два аккаунта исполнителя с одинаковым ИНН 7701234510.",
                now.AddHours(-6)),
            new FraudSignal(
                FraudSignalKind.ReviewScoring,
                "TalentLab",
                60,
                "Демонстрационный сигнал: 12 максимальных оценок без содержательного текста за 3 дня.",
                now.AddHours(-4)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
