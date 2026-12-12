using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Guarantee fund of the platform: the reserve that covers the refund of a failed pilot when the escrow
/// cannot return the money. The page shows the balance, the rules, the coverage and the operations; the
/// operator can top up the reserve and pay the refund of a failed pilot.
/// </summary>
public sealed class FundModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Fund of the platform, if it exists.</summary>
    public GuaranteeFund? Fund { get; private set; }

    /// <summary>Operations of the fund, newest first.</summary>
    public IReadOnlyList<GuaranteeFundOperation> Operations { get; private set; } = [];

    /// <summary>Rule: contribution from each paid pilot, percent.</summary>
    public int ContributionPercent { get; private set; }

    /// <summary>Rule: limit of one payout, kopecks.</summary>
    public long MaxPayoutKopecks { get; private set; }

    /// <summary>Largest escrow currently held by the platform, kopecks.</summary>
    public long MaxHeldEscrowKopecks { get; private set; }

    /// <summary>Failed pilots whose refund can be covered from the fund.</summary>
    public IReadOnlyList<(Guid Id, string Title)> FailedPilots { get; private set; } = [];

    /// <summary>Amount of a top-up in rubles.</summary>
    [BindProperty]
    public string TopUpAmountRubles { get; set; } = "50000";

    /// <summary>Amount of a payout in rubles.</summary>
    [BindProperty]
    public string PayoutAmountRubles { get; set; } = string.Empty;

    /// <summary>Failed pilot chosen for the payout.</summary>
    [BindProperty]
    public string SelectedPilotId { get; set; } = string.Empty;

    /// <summary>Last error of the page.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Tops up the reserve.</summary>
    public async Task<IActionResult> OnPostTopUpAsync(CancellationToken cancellationToken)
    {
        if (!TryParseRubles(TopUpAmountRubles, out var amountKopecks))
        {
            Error = "Введите сумму пополнения в рублях.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var fund = await GuaranteeFundService.EnsureAsync(db, configuration, cancellationToken);
        var operation = fund.TopUp(amountKopecks, "Пополнение резерва оператором платформы", DateTime.UtcNow);
        db.GuaranteeFundOperations.Add(operation);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Fund");
    }

    /// <summary>Pays the refund of a failed pilot from the reserve under the fund rules.</summary>
    public async Task<IActionResult> OnPostPayoutAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedPilotId, out var pilotId)
            || !TryParseRubles(PayoutAmountRubles, out var amountKopecks))
        {
            Error = "Выберите проваленный пилот и сумму возврата.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var pilot = await db.Pilots.FirstOrDefaultAsync(item => item.Id == pilotId, cancellationToken);
        if (pilot is null || pilot.Status != PilotStatus.Failed)
        {
            Error = "Возврат из фонда возможен только по проваленному пилоту.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var operation = await GuaranteeFundService.CoverFailureAsync(db, configuration, pilot, amountKopecks, cancellationToken);
        if (operation is null)
        {
            Error = "Фонд не может покрыть возврат: сумма превышает лимит или остаток резерва.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Fund");
    }

    /// <summary>Human label of an operation kind.</summary>
    public static string KindLabel(GuaranteeFundOperationKind kind) => kind switch
    {
        GuaranteeFundOperationKind.TopUp => "пополнение",
        GuaranteeFundOperationKind.Contribution => "отчисление",
        GuaranteeFundOperationKind.Payout => "выплата возврата",
        _ => string.Empty,
    };

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        ContributionPercent = GuaranteeFundService.ContributionPercent(configuration);
        MaxPayoutKopecks = GuaranteeFundService.MaxPayoutKopecks(configuration);
        Fund = await db.GuaranteeFunds
            .Include(fund => fund.Operations)
            .OrderBy(fund => fund.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        Operations = Fund?.Operations ?? [];
        MaxHeldEscrowKopecks = await db.Escrows
            .Where(escrow => escrow.Status == EscrowStatus.Held)
            .Select(escrow => (long?)escrow.AmountKopecks)
            .MaxAsync(cancellationToken) ?? 0;
        FailedPilots = await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Failed)
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .Select(pilot => new ValueTuple<Guid, string>(pilot.Id, pilot.Title))
            .ToListAsync(cancellationToken);
    }

    private static bool TryParseRubles(string? text, out long kopecks)
    {
        kopecks = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().Replace(" ", string.Empty).Replace("\u00A0", string.Empty).Replace(',', '.');
        if (!decimal.TryParse(
                normalized,
                System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,
                out var rubles)
            || rubles <= 0)
        {
            return false;
        }

        kopecks = (long)(rubles * 100);
        return true;
    }
}
