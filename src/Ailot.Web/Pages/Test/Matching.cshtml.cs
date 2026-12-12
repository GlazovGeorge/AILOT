using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>One executor offered for the task, with the facts the matching explanation rests on.</summary>
public sealed record SellerMatch(
    string Name,
    string Description,
    string Slug,
    int ProductCount,
    IReadOnlyList<string> Categories,
    int ConfirmedPilots,
    int TotalPilots,
    string? Industries,
    string? Stack,
    bool Verified,
    bool Pro,
    int RiskScore,
    string RiskLevel,
    string RiskReason);

/// <summary>
/// Executor matching: active executors ranked by confirmed pilots and catalog coverage, the task
/// wording taken from the saved draft.
/// </summary>
public sealed class MatchingModel(AilotDbContext db, ISettingsStore settingsStore) : PageModel
{
    /// <summary>Executors offered for the task, best first.</summary>
    public IReadOnlyList<SellerMatch> Matches { get; private set; } = [];

    /// <summary>Task wording from the draft, when the visitor came from one.</summary>
    public string? TaskTitle { get; private set; }

    /// <summary>Active industry filter, when set.</summary>
    public string? Industry { get; private set; }

    /// <summary>True when only verified companies are shown.</summary>
    public bool VerifiedOnly { get; private set; }

    /// <summary>True when the matching mechanics is switched off by the platform feature flag.</summary>
    public bool MatchingDisabledByFlag { get; private set; }

    /// <summary>Mail of the new-task subscription.</summary>
    [BindProperty]
    public string SubscribeEmail { get; set; } = string.Empty;

    /// <summary>True after the subscription was stored.</summary>
    public bool Subscribed { get; private set; }

    /// <summary>Confirmed cases already delivered on the platform — precedents for the task.</summary>
    public IReadOnlyList<ConfirmedCase> Cases { get; private set; } = [];

    /// <summary>Median price of a solution on the platform, kopecks — the price benchmark.</summary>
    public long MedianPriceKopecks { get; private set; }

    /// <summary>Stores a subscription to tasks matching the current industry filter.</summary>
    public async Task<IActionResult> OnPostSubscribeAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(SubscribeEmail) || !SubscribeEmail.Contains('@', StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(SubscribeEmail), "Проверьте почту.");
            await OnGetAsync(null, Industry, VerifiedOnly, cancellationToken);
            return Page();
        }

        db.Subscriptions.Add(new Subscription(SubscribeEmail, Industry, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Subscribed = true;
        await OnGetAsync(null, Industry, VerifiedOnly, cancellationToken);
        return Page();
    }

    public async Task OnGetAsync(
        Guid? draftId, string? industry, bool verified, CancellationToken cancellationToken)
    {
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry;
        VerifiedOnly = verified;
        if (draftId is { } id)
        {
            TaskTitle = await db.TaskDrafts
                .Where(t => t.Id == id)
                .Select(t => t.Title)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var sellers = await db.Sellers
            .Where(s => s.State == SellerState.Active)
            .Select(s => new { s.Id, s.UserId, s.Name, s.Description, s.Slug, s.Industries, s.Stack, Verified = s.VerifiedAtUtc != null })
            .ToListAsync(cancellationToken);

        var products = await db.Products
            .Where(p => p.IsActive)
            .Select(p => new { p.SellerId, Category = p.Category.Name })
            .ToListAsync(cancellationToken);

        var pilots = await db.Pilots
            .Select(p => new { p.Id, p.ExecutorUserId, p.Status })
            .ToListAsync(cancellationToken);
        var disputePilotIds = await db.Escrows
            .Where(escrow => escrow.Status == EscrowStatus.Dispute && escrow.PilotId != null)
            .Select(escrow => escrow.PilotId!.Value)
            .ToListAsync(cancellationToken);
        var fraudSubjects = await db.FraudSignals
            .Where(signal => signal.Status != FraudSignalStatus.Dismissed)
            .Select(signal => signal.Subject)
            .ToListAsync(cancellationToken);
        var proSellers = (await db.ProSubscriptions
            .Where(subscription => subscription.Plan == ProPlan.Pro)
            .Select(subscription => subscription.SellerName)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var matches = new List<SellerMatch>();
        foreach (var seller in sellers)
        {
            var confirmed = pilots.Count(pilot => pilot.ExecutorUserId == seller.UserId && pilot.Status == PilotStatus.Confirmed);
            var failed = pilots.Count(pilot => pilot.ExecutorUserId == seller.UserId && pilot.Status == PilotStatus.Failed);
            var total = pilots.Count(pilot => pilot.ExecutorUserId == seller.UserId);
            var openDisputes = pilots
                .Where(pilot => pilot.ExecutorUserId == seller.UserId && disputePilotIds.Contains(pilot.Id))
                .Count();
            var activeFraud = fraudSubjects.Count(subject =>
                subject.Contains(seller.Name, StringComparison.OrdinalIgnoreCase));
            var risk = SellerRisk.Estimate(new SellerRisk.Input(
                confirmed,
                failed,
                openDisputes,
                activeFraud,
                seller.Verified));
            matches.Add(new SellerMatch(
                seller.Name,
                seller.Description,
                seller.Slug.Value,
                products.Count(product => product.SellerId == seller.Id),
                products.Where(product => product.SellerId == seller.Id).Select(product => product.Category).Distinct().OrderBy(category => category).ToList(),
                confirmed,
                total,
                seller.Industries,
                seller.Stack,
                seller.Verified,
                proSellers.Contains(seller.Name),
                risk.Score,
                risk.Level,
                risk.Reasons.FirstOrDefault() ?? string.Empty));
        }

        Matches = matches
            .OrderByDescending(m => m.Pro)
            .ThenByDescending(m => m.ConfirmedPilots)
            .ThenByDescending(m => m.ProductCount)
            .Take(3)
            .ToList();

        // Filters of the deal narrow the offer: verified companies and a matching industry.
        if (VerifiedOnly)
        {
            Matches = Matches.Where(m => m.Verified).ToList();
        }

        if (Industry is not null)
        {
            Matches = Matches
                .Where(m => m.Industries is not null && m.Industries.Contains(Industry, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        Cases = await db.ConfirmedCases
            .OrderByDescending(c => c.CreatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);

        var prices = await db.Products
            .Where(p => p.IsActive)
            .Select(p => p.PriceKopecks)
            .ToListAsync(cancellationToken);
        prices.Sort();
        MedianPriceKopecks = prices.Count == 0 ? 0 : prices[prices.Count / 2];

        var matchingFlag = await settingsStore.GetAsync("feature:matching", cancellationToken);
        if (string.Equals(matchingFlag, "false", StringComparison.OrdinalIgnoreCase))
        {
            Matches = [];
            MatchingDisabledByFlag = true;
        }
    }

    /// <summary>Two-letter avatar caption.</summary>
    public static string Initials(string name) =>
        name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
}
