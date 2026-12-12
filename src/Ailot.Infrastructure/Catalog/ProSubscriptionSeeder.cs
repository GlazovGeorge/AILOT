using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo Pro subscriptions: the first two executors are on the paid plan, the others on the free
/// plan. Idempotent: any subscription stops it.
/// </summary>
public static class ProSubscriptionSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ProSubscriptions.AnyAsync(cancellationToken))
        {
            return;
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var price = configuration.GetValue("Platform:ProPlan:PriceKopecks", 490_000);
        var maxSolutions = configuration.GetValue("Platform:ProPlan:MaxSolutions", 20);
        var maxResponses = configuration.GetValue("Platform:ProPlan:MaxResponses", 50);
        var freeSolutions = configuration.GetValue("Platform:ProPlan:FreeSolutions", 5);
        var freeResponses = configuration.GetValue("Platform:ProPlan:FreeResponses", 10);

        var sellers = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var subscriptions = new List<ProSubscription>();
        for (var index = 0; index < sellers.Count; index++)
        {
            var subscription = new ProSubscription(sellers[index].Name, freeSolutions, freeResponses, now.AddDays(-30));
            if (index < 2)
            {
                subscription.Upgrade(price, maxSolutions, maxResponses, now.AddDays(30), now.AddDays(-30));
                for (var response = 0; response < 3 + index * 4; response++)
                {
                    subscription.RegisterResponse(now.AddDays(-10 + response));
                }
            }

            subscriptions.Add(subscription);
        }

        db.ProSubscriptions.AddRange(subscriptions);
        await db.SaveChangesAsync(cancellationToken);
    }
}
