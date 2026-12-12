using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the pool of independent arbitrators with their public statistics and keeps an open dispute in
/// the demo data so the arbitration screen has work to show. Idempotent: every part is created only
/// when it is missing.
/// </summary>
public static class ArbitratorSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var now = DateTime.UtcNow;

        if (!await db.Arbitrators.AnyAsync(cancellationToken))
        {
            var anna = new Arbitrator("Анна Лебедева", "KPI продуктовых пилотов, метрики качества", now.AddDays(-90));
            for (var index = 0; index < 12; index++)
            {
                anna.RegisterDecision(index % 2 == 0 ? ArbitrationVerdict.Customer : ArbitrationVerdict.Executor);
            }

            var dmitry = new Arbitrator("Дмитрий Волков", "Интеграции 1С и корпоративные системы", now.AddDays(-75));
            for (var index = 0; index < 8; index++)
            {
                dmitry.RegisterDecision(index % 3 == 0 ? ArbitrationVerdict.Executor : ArbitrationVerdict.Customer);
            }

            var elena = new Arbitrator("Елена Морозова", "ИИ-ассистенты и обработка обращений", now.AddDays(-40));
            for (var index = 0; index < 3; index++)
            {
                elena.RegisterDecision(index < 2 ? ArbitrationVerdict.Customer : ArbitrationVerdict.Executor);
            }

            db.Arbitrators.AddRange(anna, dmitry, elena);
            await db.SaveChangesAsync(cancellationToken);
        }

        var hasDispute = await db.Escrows.AnyAsync(escrow => escrow.Status == EscrowStatus.Dispute, cancellationToken);
        if (!hasDispute)
        {
            var escrow = new Escrow(null, "ООО «Северный Ветер»", 90_000_00, now.AddDays(-5));
            escrow.Hold(now.AddDays(-5));
            escrow.Dispute(now.AddDays(-2));
            db.Escrows.Add(escrow);
            await db.SaveChangesAsync(cancellationToken);

            // Имя «ООО «Северный Ветер»» совпадает с демо-заказчиком из клиентской базы — эскроу
            // получает настоящую связь, а не только снимок имени.
            await CustomerLinks.LinkEscrowsByNameAsync(db, cancellationToken);
        }
    }
}
