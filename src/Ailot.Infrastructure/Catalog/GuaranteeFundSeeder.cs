using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo guarantee fund: the initial reserve, the contributions of the paid escrows, a failed
/// pilot whose money was already paid out and the payout that covered the refund. Idempotent: every
/// part is created only when it is missing.
/// </summary>
public static class GuaranteeFundSeeder
{
    private const string FailedPilotTitle = "Прогноз спроса на склад";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var now = DateTime.UtcNow;
        var hadFund = await db.GuaranteeFunds.AnyAsync(cancellationToken);
        var fund = await GuaranteeFundService.EnsureAsync(db, configuration, cancellationToken);

        if (!hadFund)
        {
            var percent = GuaranteeFundService.ContributionPercent(configuration);
            var escrows = await db.Escrows.OrderBy(escrow => escrow.CreatedAtUtc).ToListAsync(cancellationToken);
            var contributions = new List<GuaranteeFundOperation>();
            foreach (var escrow in escrows.Where(item => item.Status is EscrowStatus.Held or EscrowStatus.Paid))
            {
                var contribution = escrow.AmountKopecks * percent / 100;
                if (contribution > 0)
                {
                    contributions.Add(fund.Contribute(
                        contribution,
                        $"Отчисление {percent} % с оплаты пилота ({escrow.ClientName})",
                        escrow.PilotId,
                        escrow.CreatedAtUtc));
                }
            }

            db.GuaranteeFundOperations.AddRange(contributions);
            await db.SaveChangesAsync(cancellationToken);
        }

        // The demo failure: the pilot failed after its money was already paid out, so the escrow cannot
        // return it and the reserve covers the refund.
        var failed = await db.Pilots
            .FirstOrDefaultAsync(pilot => pilot.Title == FailedPilotTitle, cancellationToken);
        if (failed is null)
        {
            var userId = await db.Users.Select(user => user.Id).FirstOrDefaultAsync(cancellationToken);
            if (userId is null)
            {
                return;
            }

            failed = new Pilot(FailedPilotTitle, "Точность прогноза ≥ 85 %", userId, now.AddDays(-12));
            failed.Start(now.AddDays(-12));
            failed.Fail(now.AddDays(-4));
            var failedEscrow = new Escrow(failed.Id, "ООО «Балтлес»", 120_000_00, now.AddDays(-12));
            failedEscrow.Hold(now.AddDays(-12));
            failedEscrow.Pay(0, now.AddDays(-6));
            db.Pilots.Add(failed);
            db.Escrows.Add(failedEscrow);
            await db.SaveChangesAsync(cancellationToken);

            // Заказчик пилота восстанавливается по его оплате: у пилота нет снимка имени, у эскроу
            // «ООО «Балтлес»» есть. Если такого клиента в базе нет — обе строки остаются без связи.
            await CustomerLinks.LinkEscrowsByNameAsync(db, cancellationToken);
            await CustomerLinks.LinkPilotsByEscrowAsync(db, cancellationToken);
        }

        var covered = await db.GuaranteeFundOperations
            .AnyAsync(operation => operation.PilotId == failed.Id && operation.Kind == GuaranteeFundOperationKind.Payout, cancellationToken);
        if (!covered)
        {
            var amount = await db.Escrows
                .Where(escrow => escrow.PilotId == failed.Id)
                .Select(escrow => (long?)escrow.AmountKopecks)
                .FirstOrDefaultAsync(cancellationToken) ?? 120_000_00;
            await GuaranteeFundService.CoverFailureAsync(db, configuration, failed, amount, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
