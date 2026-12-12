using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo cash receipt of the money already held for the running pilot. Idempotent: any
/// receipt stops it.
/// </summary>
public static class PaymentReceiptSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.PaymentReceipts.AnyAsync(cancellationToken))
        {
            return;
        }

        var held = await db.Escrows
            .Where(e => e.Status == EscrowStatus.Held && e.PilotId != null)
            .OrderBy(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (held is null)
        {
            return;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var prefix = configuration.GetValue("Platform:Payments:ReceiptPrefix", "AILOT");
        var now = DateTime.UtcNow;
        var receipt = new PaymentReceipt(
            held.Id,
            held.PilotId,
            held.AmountKopecks,
            held.PaymentMethod,
            PaymentReceiptNumbering.Format(prefix, now.Year, 1),
            DemoFiscalData.For(1),
            now.AddDays(-2));

        db.PaymentReceipts.Add(receipt);
        await db.SaveChangesAsync(cancellationToken);
    }
}
