using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// End-to-end attribution: the UTM parameters of the visit are fixed on the platform, the deal is
/// attributed to the visit, so the source-to-payment report shows the channel down to the payment.
/// </summary>
public sealed class AttributionModel(AilotDbContext db) : PageModel
{
    /// <summary>True when the visit was recorded from the UTM parameters.</summary>
    public bool VisitRecorded { get; private set; }

    /// <summary>Source of the recorded visit.</summary>
    public string? VisitSource { get; private set; }

    /// <summary>Channel rows of the report.</summary>
    public IReadOnlyList<SourceRow> Report { get; private set; } = [];

    /// <summary>Total visits of the report.</summary>
    public int TotalVisits { get; private set; }

    /// <summary>Total deals of the report.</summary>
    public int TotalDeals { get; private set; }

    /// <summary>Total revenue of the report, kopecks.</summary>
    public long TotalRevenueKopecks { get; private set; }

    /// <summary>Recent visits of the platform.</summary>
    public IReadOnlyList<AttributionVisit> RecentVisits { get; private set; } = [];

    /// <summary>Visit of the deal form.</summary>
    [BindProperty]
    public string SelectedVisitId { get; set; } = string.Empty;

    /// <summary>Amount of the deal in rubles.</summary>
    [BindProperty]
    public string DealAmountInput { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Channel of the attribution report.</summary>
    public sealed record SourceRow(string Source, string Mediums, int Visits, int Deals, long RevenueKopecks, int Conversion);

    public async Task OnGetAsync(
        string? utm_source,
        string? utm_medium,
        string? utm_campaign,
        string? landing,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(utm_source))
        {
            db.AttributionVisits.Add(new AttributionVisit(
                utm_source,
                utm_medium ?? string.Empty,
                utm_campaign ?? string.Empty,
                landing ?? HttpContext.Request.Path,
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            VisitRecorded = true;
            VisitSource = utm_source;
        }

        await LoadAsync(cancellationToken);
    }

    /// <summary>Records the deal attributed to the visit.</summary>
    public async Task<IActionResult> OnPostRegisterDealAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedVisitId, out var visitId))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите визит.";
            return Page();
        }

        var visit = await db.AttributionVisits.FirstOrDefaultAsync(item => item.Id == visitId, cancellationToken);
        if (visit is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Визит не найден.";
            return Page();
        }

        if (!long.TryParse(DealAmountInput.Replace(" ", string.Empty).Replace(',', '.').Split('.')[0], out var rubles) || rubles <= 0)
        {
            await LoadAsync(cancellationToken);
            Error = "Укажите сумму сделки в рублях, например 180000.";
            return Page();
        }

        db.AttributionDeals.Add(new AttributionDeal(visit.Id, rubles * 100, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Message = $"Сделка на {rubles:N0} ₽ привязана к визиту из {visit.Source}.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var visits = await db.AttributionVisits
            .OrderByDescending(visit => visit.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var deals = await db.AttributionDeals.ToListAsync(cancellationToken);
        RecentVisits = visits.Take(10).ToList();
        Report = visits
            .GroupBy(visit => visit.Source)
            .OrderByDescending(group => group.Count())
            .Select(group =>
            {
                var visitIds = group.Select(visit => visit.Id).ToHashSet();
                var channelDeals = deals.Where(deal => visitIds.Contains(deal.VisitId)).ToList();
                return new SourceRow(
                    group.Key,
                    string.Join(", ", group.Select(visit => visit.Medium).Where(medium => medium.Length > 0).Distinct()),
                    group.Count(),
                    channelDeals.Count,
                    channelDeals.Sum(deal => deal.AmountKopecks),
                    RoiCalculator.Share(channelDeals.Count, group.Count()));
            })
            .ToList();
        TotalVisits = Report.Sum(row => row.Visits);
        TotalDeals = Report.Sum(row => row.Deals);
        TotalRevenueKopecks = Report.Sum(row => row.RevenueKopecks);
    }
}
