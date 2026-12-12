using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo marketing visits with the UTM parameters and the deals attributed to them, so the
/// source-to-payment report has data from the first screen. Idempotent: any visit stops it.
/// </summary>
public static class MarketingSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.AttributionVisits.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var google = new AttributionVisit("google", "cpc", "brand-search", "/catalog", now.AddDays(-12));
        var telegram = new AttributionVisit("telegram", "social", "ai-digest", "/Test/Guides", now.AddDays(-8));
        var direct = new AttributionVisit("direct", string.Empty, string.Empty, "/", now.AddDays(-5));
        var refer = new AttributionVisit("habr", "referral", "ai-marketplace", "/Test/Cases", now.AddDays(-3));
        db.AttributionVisits.AddRange(google, telegram, direct, refer);
        await db.SaveChangesAsync(cancellationToken);

        db.AttributionDeals.AddRange(
            new AttributionDeal(google.Id, 180_000_00, now.AddDays(-10)),
            new AttributionDeal(telegram.Id, 120_000_00, now.AddDays(-6)),
            new AttributionDeal(google.Id, 240_000_00, now.AddDays(-2)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
