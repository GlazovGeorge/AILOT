using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo documents of pilot deals once: an issued invoice of the running pilot and a signed
/// invoice and act of the confirmed pilot. Idempotent: any document stops it.
/// </summary>
public static class PilotDocumentSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.PilotDocuments.AnyAsync(cancellationToken))
        {
            return;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var prefix = configuration.GetValue("Platform:Documents:NumberPrefix", "AILOT");
        var now = DateTime.UtcNow;
        var year = now.Year;
        var invoiceSequence = 1;
        var actSequence = 1;

        var pilots = await db.Pilots.ToListAsync(cancellationToken);
        var running = pilots.FirstOrDefault(p => p.Status == PilotStatus.Running);
        var confirmed = pilots.FirstOrDefault(p => p.Status == PilotStatus.Confirmed);
        var documents = new List<PilotDocument>();

        if (running is not null)
        {
            var escrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == running.Id, cancellationToken);
            var amount = escrow?.AmountKopecks ?? 120_000_00;
            var invoice = new PilotDocument(
                running.Id,
                PilotDocumentKind.Invoice,
                PilotDocumentNumbering.Format(prefix, PilotDocumentKind.Invoice, year, invoiceSequence++),
                amount,
                now.AddDays(-2));
            invoice.Issue(now.AddDays(-2));
            documents.Add(invoice);
        }

        if (confirmed is not null)
        {
            var amount = 150_000_00;
            var invoice = new PilotDocument(
                confirmed.Id,
                PilotDocumentKind.Invoice,
                PilotDocumentNumbering.Format(prefix, PilotDocumentKind.Invoice, year, invoiceSequence++),
                amount,
                now.AddDays(-20));
            invoice.Issue(now.AddDays(-20));
            invoice.SignByCustomer(now.AddDays(-19), "AILOT-CUST-20261122-0002");
            invoice.SignByExecutor(now.AddDays(-19), "AILOT-EXEC-20261122-0002");

            var act = new PilotDocument(
                confirmed.Id,
                PilotDocumentKind.Act,
                PilotDocumentNumbering.Format(prefix, PilotDocumentKind.Act, year, actSequence++),
                amount,
                now.AddDays(-10));
            act.Issue(now.AddDays(-10));
            act.SignByCustomer(now.AddDays(-9), "AILOT-CUST-20261202-0001");
            act.SignByExecutor(now.AddDays(-9), "AILOT-EXEC-20261202-0001");

            documents.Add(invoice);
            documents.Add(act);
        }

        if (documents.Count > 0)
        {
            db.PilotDocuments.AddRange(documents);
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
