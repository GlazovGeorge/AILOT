using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Anti-fraud register of the platform: suspicious review scoring, duplicate accounts and payment
/// anomalies. The scanner of the platform adds new signals from the live data, the operator confirms,
/// dismisses or blocks the subject; the block threshold is a platform setting.
/// </summary>
public sealed class AntifraudModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Fraud signals, new ones first.</summary>
    public IReadOnlyList<FraudSignal> Signals { get; private set; } = [];

    /// <summary>Risk score from which the subject can be blocked, a platform setting.</summary>
    public int BlockThreshold { get; private set; } = 70;

    /// <summary>Scanned signals that are not in the register yet.</summary>
    public int AddedByLastScan { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(int? scanned, CancellationToken cancellationToken)
    {
        AddedByLastScan = scanned ?? 0;
        await LoadAsync(cancellationToken);
    }

    /// <summary>Runs the scanner and adds the new suspicious signals to the register.</summary>
    public async Task<IActionResult> OnPostScanAsync(CancellationToken cancellationToken)
    {
        var found = await FraudScanner.ScanAsync(db, cancellationToken);
        var known = await db.FraudSignals
            .Select(signal => new { signal.Kind, signal.Subject })
            .ToListAsync(cancellationToken);
        var added = 0;
        foreach (var signal in found)
        {
            if (known.Any(item => item.Kind == signal.Kind && item.Subject == signal.Subject))
            {
                continue;
            }

            db.FraudSignals.Add(signal);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Antifraud", new { scanned = added });
    }

    /// <summary>Confirms the violation of the signal.</summary>
    public async Task<IActionResult> OnPostConfirmAsync(Guid id, CancellationToken cancellationToken)
    {
        var signal = await db.FraudSignals.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (signal is not null)
        {
            try
            {
                signal.Confirm(DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
            }
        }

        return Error is null ? RedirectToPage("/Test/Antifraud") : await ErrorPageAsync(cancellationToken);
    }

    /// <summary>Marks the signal as a false positive.</summary>
    public async Task<IActionResult> OnPostDismissAsync(Guid id, CancellationToken cancellationToken)
    {
        var signal = await db.FraudSignals.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (signal is not null)
        {
            try
            {
                signal.Dismiss(DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
            }
        }

        return Error is null ? RedirectToPage("/Test/Antifraud") : await ErrorPageAsync(cancellationToken);
    }

    /// <summary>Blocks the subject of the signal when the risk reaches the threshold and the account exists.</summary>
    public async Task<IActionResult> OnPostBlockAsync(Guid id, CancellationToken cancellationToken)
    {
        var signal = await db.FraudSignals.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (signal is null)
        {
            return RedirectToPage("/Test/Antifraud");
        }

        var threshold = configuration.GetValue("Platform:FraudBlockThreshold", 70);
        if (signal.RiskScore < threshold)
        {
            Error = $"Риск {signal.RiskScore} ниже порога блокировки {threshold}: сигнал нельзя заблокировать автоматически.";
            return await ErrorPageAsync(cancellationToken);
        }

        var seller = await db.Sellers.FirstOrDefaultAsync(item => item.Name == signal.Subject, cancellationToken);
        if (seller is null)
        {
            Error = "У субъекта сигнала нет аккаунта на площадке — блокировка недоступна, передайте данные в реестр.";
            return await ErrorPageAsync(cancellationToken);
        }

        try
        {
            if (seller.State == SellerState.Active)
            {
                seller.Block();
            }

            signal.Block(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException error)
        {
            Error = error.Message;
            return await ErrorPageAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Antifraud");
    }

    private async Task<IActionResult> ErrorPageAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        BlockThreshold = configuration.GetValue("Platform:FraudBlockThreshold", 70);
        Signals = await db.FraudSignals
            .OrderBy(signal => signal.Status)
            .ThenByDescending(signal => signal.RiskScore)
            .ToListAsync(cancellationToken);
    }
}
