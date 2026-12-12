using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Partner program of the consultants: the referral link records the visit, the deal records the
/// commission of the partner percent. The funnel of every partner is visible on the same screen.
/// </summary>
public sealed class PartnersModel(AilotDbContext db) : PageModel
{
    /// <summary>Partners with the funnel statistics.</summary>
    public IReadOnlyList<PartnerRow> Partners { get; private set; } = [];

    /// <summary>True when the visit by the referral link was recorded.</summary>
    public bool ReferralRecorded { get; private set; }

    /// <summary>Code of the recorded referral visit.</summary>
    public string? ReferralCode { get; private set; }

    /// <summary>Code of the deal form.</summary>
    [BindProperty]
    public string DealCode { get; set; } = string.Empty;

    /// <summary>Amount of the deal in rubles.</summary>
    [BindProperty]
    public string DealAmountInput { get; set; } = string.Empty;

    /// <summary>Description of the deal.</summary>
    [BindProperty]
    public string DealDescription { get; set; } = string.Empty;

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Partner with the funnel statistics.</summary>
    public sealed record PartnerRow(
        PartnerConsultant Partner,
        int Clicks,
        int Deals,
        long AmountKopecks,
        long CommissionKopecks);

    public async Task OnGetAsync(string? refer, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(refer))
        {
            var partner = await db.PartnerConsultants
                .FirstOrDefaultAsync(item => item.Code == refer.Trim().ToUpper(), cancellationToken);
            if (partner is not null)
            {
                db.PartnerClicks.Add(new PartnerClick(partner.Id, partner.Code, "ссылка", DateTime.UtcNow));
                await db.SaveChangesAsync(cancellationToken);
                ReferralRecorded = true;
                ReferralCode = partner.Code;
            }
        }

        await LoadAsync(cancellationToken);
    }

    /// <summary>Records the deal brought by the partner code.</summary>
    public async Task<IActionResult> OnPostRegisterDealAsync(CancellationToken cancellationToken)
    {
        var partner = await db.PartnerConsultants
            .FirstOrDefaultAsync(item => item.Code == DealCode.Trim().ToUpper(), cancellationToken);
        if (partner is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Партнёр с таким кодом не найден.";
            return Page();
        }

        var normalized = DealAmountInput.Replace(" ", string.Empty).Replace(',', '.');
        if (!long.TryParse(normalized.Split('.')[0], out var rubles) || rubles <= 0)
        {
            await LoadAsync(cancellationToken);
            Error = "Укажите сумму сделки в рублях, например 450000.";
            return Page();
        }

        db.PartnerDeals.Add(new PartnerDeal(partner.Id, rubles * 100, DealDescription, DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        var commission = partner.Commission(rubles * 100);
        Message = $"Сделка на {rubles:N0} ₽ записана за {partner.Name}: комиссия {(commission / 100).ToString("N0")} ₽ ({partner.Percent} %).";
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var partners = await db.PartnerConsultants
            .OrderByDescending(partner => partner.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var clicks = await db.PartnerClicks.ToListAsync(cancellationToken);
        var deals = await db.PartnerDeals.ToListAsync(cancellationToken);
        Partners = partners
            .Select(partner =>
            {
                var partnerDeals = deals.Where(deal => deal.PartnerId == partner.Id).ToList();
                var amount = partnerDeals.Sum(deal => deal.AmountKopecks);
                return new PartnerRow(
                    partner,
                    clicks.Count(click => click.PartnerId == partner.Id),
                    partnerDeals.Count,
                    amount,
                    partner.Commission(amount));
            })
            .ToList();
    }
}
