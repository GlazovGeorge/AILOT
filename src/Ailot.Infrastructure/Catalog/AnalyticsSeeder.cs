using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo deals of the previous months for the customer dashboard and the cohort table: the
/// escrows with the finished, refunded and held states. Idempotent: it adds the deals only once, while the
/// demo has fewer than ten escrows.
/// </summary>
public static class AnalyticsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Escrows.CountAsync(cancellationToken) >= 10)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var paidOne = new Escrow(null, "ООО «Северный склад»", 180_000_00, now.AddMonths(-3).AddDays(-4));
        paidOne.Hold(paidOne.CreatedAtUtc.AddDays(1));
        paidOne.Pay(5_400_00, now.AddMonths(-3).AddDays(20));

        var paidTwo = new Escrow(null, "ООО «ТоргСеть Юг»", 240_000_00, now.AddMonths(-2).AddDays(-6));
        paidTwo.Hold(paidTwo.CreatedAtUtc.AddDays(1));
        paidTwo.Pay(7_200_00, now.AddMonths(-2).AddDays(18));

        var refunded = new Escrow(null, "ООО «Аналитика Плюс»", 120_000_00, now.AddMonths(-2).AddDays(-2));
        refunded.Hold(refunded.CreatedAtUtc.AddDays(1));
        refunded.Refund(now.AddMonths(-2).AddDays(14));

        var held = new Escrow(null, "ИП Ковалёв", 96_000_00, now.AddMonths(-1).AddDays(-3));
        held.Hold(held.CreatedAtUtc.AddDays(1), PaymentMethod.Sbp);

        db.Escrows.AddRange(paidOne, paidTwo, refunded, held);
        await db.SaveChangesAsync(cancellationToken);

        // Если заказчик с таким именем уже есть в клиентской базе — связываем; иначе остаётся снимок.
        await CustomerLinks.LinkEscrowsByNameAsync(db, cancellationToken);
    }
}
