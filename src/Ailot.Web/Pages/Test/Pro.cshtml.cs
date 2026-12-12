using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Pro subscription of the executors: the paid plan with the limits of solutions and responses, the
/// statistics of usage and the priority placement in the matching. Payment is simulated in the prototype.
/// </summary>
public sealed class ProModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Subscription with the count of its solution cards.</summary>
    public sealed record Row(ProSubscription Subscription, int SolutionCount);

    /// <summary>Subscriptions of the executors.</summary>
    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>Monthly price of the Pro plan, a platform setting.</summary>
    public long PriceKopecks { get; private set; }

    /// <summary>Solution limit of the Pro plan, a platform setting.</summary>
    public int ProSolutions { get; private set; }

    /// <summary>Response limit of the Pro plan, a platform setting.</summary>
    public int ProResponses { get; private set; }

    /// <summary>Solution limit of the free plan, a platform setting.</summary>
    public int FreeSolutions { get; private set; }

    /// <summary>Response limit of the free plan, a platform setting.</summary>
    public int FreeResponses { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Upgrades the executor to the Pro plan for the next 30 days.</summary>
    public async Task<IActionResult> OnPostUpgradeAsync(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await db.ProSubscriptions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (subscription is not null && !subscription.IsPro)
        {
            var now = DateTime.UtcNow;
            subscription.Upgrade(
                configuration.GetValue("Platform:ProPlan:PriceKopecks", 490_000),
                configuration.GetValue("Platform:ProPlan:MaxSolutions", 20),
                configuration.GetValue("Platform:ProPlan:MaxResponses", 50),
                now.AddDays(30),
                now);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pro");
    }

    /// <summary>Cancels the Pro plan of the executor.</summary>
    public async Task<IActionResult> OnPostCancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var subscription = await db.ProSubscriptions.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (subscription is not null && subscription.IsPro)
        {
            subscription.Cancel(
                configuration.GetValue("Platform:ProPlan:FreeSolutions", 5),
                configuration.GetValue("Platform:ProPlan:FreeResponses", 10),
                DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Pro");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        PriceKopecks = configuration.GetValue("Platform:ProPlan:PriceKopecks", 490_000);
        ProSolutions = configuration.GetValue("Platform:ProPlan:MaxSolutions", 20);
        ProResponses = configuration.GetValue("Platform:ProPlan:MaxResponses", 50);
        FreeSolutions = configuration.GetValue("Platform:ProPlan:FreeSolutions", 5);
        FreeResponses = configuration.GetValue("Platform:ProPlan:FreeResponses", 10);

        var subscriptions = await db.ProSubscriptions
            .OrderByDescending(subscription => subscription.Plan)
            .ThenBy(subscription => subscription.SellerName)
            .ToListAsync(cancellationToken);
        var sellers = await db.Sellers
            .Select(seller => new { seller.Name, seller.Id })
            .ToListAsync(cancellationToken);
        var products = await db.Products
            .Where(product => product.IsActive)
            .Select(product => product.SellerId)
            .ToListAsync(cancellationToken);
        var sellerIdByName = sellers.ToDictionary(seller => seller.Name, seller => seller.Id);
        Rows = subscriptions
            .Select(subscription => new Row(
                subscription,
                sellerIdByName.TryGetValue(subscription.SellerName, out var sellerId)
                    ? products.Count(id => id == sellerId)
                    : 0))
            .ToList();
    }
}
