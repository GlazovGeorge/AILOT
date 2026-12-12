using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds escrow records in every state once and splits the money of a held escrow into milestones.
/// Idempotent: existing records are not duplicated, only a missing milestone plan is added.
/// </summary>
public static class EscrowSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var plan = EscrowMilestoneSettings.Read(configuration);
        var now = DateTime.UtcNow;

        if (!await db.Escrows.AnyAsync(cancellationToken))
        {
            var held = new Escrow(null, "ООО «Ромашка»", 120_000_00, now.AddDays(-2));
            held.Hold(now.AddDays(-2), PaymentMethod.Sbp);

            var paid = new Escrow(null, "ООО «Контур-Трейд»", 150_000_00, now.AddDays(-24));
            paid.Hold(now.AddDays(-24));
            paid.Pay(4_500_00, now.AddDays(-10));

            var refunded = new Escrow(null, "ООО «Стройбаза Юг»", 98_000_00, now.AddDays(-32));
            refunded.Hold(now.AddDays(-32));
            refunded.Refund(now.AddDays(-14));

            var disputed = new Escrow(null, "ИП Смирнов А. В.", 64_000_00, now.AddDays(-16));
            disputed.Hold(now.AddDays(-16));
            disputed.Dispute(now.AddDays(-6));

            var waiting = new Escrow(null, "ООО «Балтлес»", 180_000_00, now.AddDays(-1));

            db.Escrows.AddRange(held, paid, refunded, disputed, waiting);
            await db.SaveChangesAsync(cancellationToken);
        }

        await BackfillMilestonesAsync(db, plan, cancellationToken);

        // Демо-имена эскроу, совпадающие с клиентской базой (заказчик уже заведён другой частью
        // демо-данных), получают настоящую связь; остальные остаются со снимком имени.
        await CustomerLinks.LinkEscrowsByNameAsync(db, cancellationToken);
    }

    /// <summary>
    /// Adds the milestone plan to held escrows created before milestones existed and attaches the held
    /// escrow of the demo data to the running pilot so the pilot card shows its milestones.
    /// </summary>
    private static async Task BackfillMilestonesAsync(
        AilotDbContext db,
        IReadOnlyList<(string Title, int Percent)> plan,
        CancellationToken cancellationToken)
    {
        var changed = false;
        var runningPilot = await db.Pilots
            .Where(p => p.Status == PilotStatus.Running)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        var held = await db.Escrows
            .Include(e => e.Milestones)
            .Where(e => e.Status == EscrowStatus.Held)
            .OrderBy(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (runningPilot is not null
            && !await db.Escrows.AnyAsync(e => e.PilotId == runningPilot.Id, cancellationToken))
        {
            var unlinked = held.FirstOrDefault(e => e.PilotId is null);
            if (unlinked is not null)
            {
                unlinked.LinkPilot(runningPilot.Id);
                changed = true;
            }
        }

        var now = DateTime.UtcNow;
        foreach (var escrow in held.Where(e => !e.HasMilestones))
        {
            var created = escrow.PlanMilestones(plan);
            db.EscrowMilestones.AddRange(created);
            changed = true;
        }

        // The demo shows the mechanics on a live record: the first milestone of the oldest held
        // escrow is already unlocked, the others wait for their stage.
        var first = held.FirstOrDefault(e => e.HasMilestones);
        if (first is not null && first.Milestones.All(m => m.Status == EscrowMilestoneStatus.Pending))
        {
            first.UnlockNextMilestone(now);
            changed = true;
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
