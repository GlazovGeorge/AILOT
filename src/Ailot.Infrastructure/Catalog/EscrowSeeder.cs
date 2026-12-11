using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>Seeds escrow records in every state once. Idempotent: any record stops it.</summary>
public static class EscrowSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Escrows.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var held = new Escrow(null, "ООО «Ромашка»", 120_000_00, now.AddDays(-2));
        held.Hold(now.AddDays(-2));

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
}
