using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo express audits: one completed audit of the newest solution and one requested audit.
/// Idempotent: any audit stops it.
/// </summary>
public static class SolutionAuditSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.SolutionAudits.AnyAsync(cancellationToken))
        {
            return;
        }

        var products = await db.Products
            .OrderByDescending(product => product.Id)
            .Take(2)
            .ToListAsync(cancellationToken);
        if (products.Count == 0)
        {
            return;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var price = SolutionAuditChecklist.Price(configuration);
        var now = DateTime.UtcNow;
        var audits = new List<SolutionAudit>();

        var completedProduct = products[0];
        var completed = new SolutionAudit(completedProduct.Id, completedProduct.SellerId, price, now.AddDays(-6));
        completed.Start(now.AddDays(-6));
        var evaluation = SolutionAuditChecklist.Evaluate(configuration, completedProduct.Id, completedProduct.Name, now.AddDays(-5));
        completed.Complete(evaluation.ScorePercent, evaluation.Findings, evaluation.Report, now.AddDays(-5));
        audits.Add(completed);

        if (products.Count > 1)
        {
            var requestedProduct = products[1];
            audits.Add(new SolutionAudit(requestedProduct.Id, requestedProduct.SellerId, price, now.AddDays(-1)));
        }

        db.SolutionAudits.AddRange(audits);
        await db.SaveChangesAsync(cancellationToken);
    }
}
