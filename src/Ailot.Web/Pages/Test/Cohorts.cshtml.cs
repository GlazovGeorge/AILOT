using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Cohort analysis of the funnel: the deals grouped by the month, the source of the payment and the
/// industry of the executor, with the conversion to the paid deal.
/// </summary>
public sealed class CohortsModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Active industry filter.</summary>
    public string? Industry { get; private set; }

    /// <summary>Active source filter: the payment method code.</summary>
    public string? Source { get; private set; }

    /// <summary>Industries of the funnel.</summary>
    public IReadOnlyList<string> Industries { get; private set; } = [];

    /// <summary>Sources of the funnel: the payment methods.</summary>
    public IReadOnlyList<string> Sources { get; private set; } = [];

    /// <summary>Cohort rows of the deals.</summary>
    public IReadOnlyList<CohortRow> Cohorts { get; private set; } = [];

    /// <summary>Leads by the month and the source.</summary>
    public IReadOnlyList<LeadRow> Leads { get; private set; } = [];

    /// <summary>Number of the months shown, a platform setting.</summary>
    public int Months { get; private set; }

    /// <summary>Cohort of one month.</summary>
    public sealed record CohortRow(
        string Month,
        int Deals,
        long AmountKopecks,
        int Paid,
        int Refunded,
        int Held,
        int Dispute,
        int PaidShare);

    /// <summary>Leads of one month with the per-source counts.</summary>
    public sealed record LeadRow(string Month, IReadOnlyDictionary<string, int> Counts, int Total);

    public async Task OnGetAsync(string? industry, string? source, CancellationToken cancellationToken)
    {
        Months = configuration.GetValue("Platform:Cohorts:Months", 6);
        Industry = string.IsNullOrWhiteSpace(industry) ? null : industry.Trim();
        Source = string.IsNullOrWhiteSpace(source) ? null : source.Trim();

        var sellers = await db.Sellers
            .Select(seller => new { seller.UserId, seller.Industries })
            .ToListAsync(cancellationToken);
        var pilots = await db.Pilots
            .Select(pilot => new { pilot.Id, pilot.ExecutorUserId })
            .ToListAsync(cancellationToken);
        var escrows = await db.Escrows
            .Select(escrow => new { escrow.PilotId, escrow.Status, escrow.AmountKopecks, escrow.CreatedAtUtc, escrow.PaymentMethod })
            .ToListAsync(cancellationToken);
        var leads = await db.Leads
            .Select(lead => new { lead.Source, lead.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        string IndustryOf(Guid? pilotId)
        {
            if (pilotId is null)
            {
                return "без отрасли";
            }

            var pilot = pilots.FirstOrDefault(item => item.Id == pilotId.Value);
            if (pilot is null)
            {
                return "без отрасли";
            }

            var seller = sellers.FirstOrDefault(item => item.UserId == pilot.ExecutorUserId);
            return string.IsNullOrWhiteSpace(seller?.Industries) ? "без отрасли" : seller!.Industries!;
        }

        Industries = escrows
            .Select(escrow => IndustryOf(escrow.PilotId))
            .Distinct()
            .OrderBy(value => value)
            .ToList();
        Sources = escrows
            .Select(escrow => SourceLabel(escrow.PaymentMethod))
            .Distinct()
            .OrderBy(value => value)
            .ToList();

        var filtered = escrows.Where(escrow =>
            (Industry is null || IndustryOf(escrow.PilotId) == Industry)
            && (Source is null || SourceLabel(escrow.PaymentMethod) == Source));
        var cutoff = DateTime.UtcNow.AddMonths(-Months);
        var rows = filtered
            .Where(escrow => escrow.CreatedAtUtc >= cutoff)
            .GroupBy(escrow => RoiCalculator.MonthKey(escrow.CreatedAtUtc))
            .OrderByDescending(group => group.Key)
            .Select(group =>
            {
                var items = group.ToList();
                var paid = items.Count(escrow => escrow.Status == EscrowStatus.Paid);
                return new CohortRow(
                    group.Key,
                    items.Count,
                    items.Sum(escrow => escrow.AmountKopecks),
                    paid,
                    items.Count(escrow => escrow.Status == EscrowStatus.Refunded),
                    items.Count(escrow => escrow.Status == EscrowStatus.Held),
                    items.Count(escrow => escrow.Status == EscrowStatus.Dispute),
                    RoiCalculator.Share(paid, items.Count));
            })
            .ToList();
        Cohorts = rows;

        Leads = leads
            .Where(lead => lead.CreatedAtUtc >= cutoff)
            .GroupBy(lead => RoiCalculator.MonthKey(lead.CreatedAtUtc))
            .OrderByDescending(group => group.Key)
            .Select(group => new LeadRow(
                group.Key,
                group.GroupBy(lead => lead.Source).ToDictionary(sourceGroup => sourceGroup.Key, sourceGroup => sourceGroup.Count()),
                group.Count()))
            .ToList();
    }

    /// <summary>Label of the payment method.</summary>
    public static string SourceLabel(PaymentMethod method) => method switch
    {
        PaymentMethod.Sbp => "СБП",
        PaymentMethod.Card => "карта",
        _ => "счёт",
    };
}
