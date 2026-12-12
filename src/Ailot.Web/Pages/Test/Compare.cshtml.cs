using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Side-by-side comparison of the executors the matching offers.</summary>
public sealed class CompareModel(AilotDbContext db) : PageModel
{
    /// <summary>Executors compared, best first.</summary>
    public IReadOnlyList<SellerMatch> Matches { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var sellers = await db.Sellers
            .Where(s => s.State == SellerState.Active)
            .Select(s => new { s.Id, s.UserId, s.Name, s.Description, s.Slug, s.Industries, s.Stack, Verified = s.VerifiedAtUtc != null })
            .ToListAsync(cancellationToken);

        var products = await db.Products
            .Where(p => p.IsActive)
            .Select(p => new { p.SellerId, Category = p.Category.Name })
            .ToListAsync(cancellationToken);

        var pilots = await db.Pilots
            .Select(p => new { p.ExecutorUserId, p.Status })
            .ToListAsync(cancellationToken);

        Matches = sellers
            .Select(s => new SellerMatch(
                s.Name,
                s.Description,
                s.Slug.Value,
                products.Count(p => p.SellerId == s.Id),
                products.Where(p => p.SellerId == s.Id).Select(p => p.Category).Distinct().OrderBy(c => c).ToList(),
                pilots.Count(p => p.ExecutorUserId == s.UserId && p.Status == PilotStatus.Confirmed),
                pilots.Count(p => p.ExecutorUserId == s.UserId),
                s.Industries,
                s.Stack,
                s.Verified,
                false,
                0,
                "низкий",
                "риск не рассчитывается на экране сравнения"))
            .OrderByDescending(m => m.ConfirmedPilots)
            .ThenByDescending(m => m.ProductCount)
            .Take(3)
            .ToList();
    }
}
