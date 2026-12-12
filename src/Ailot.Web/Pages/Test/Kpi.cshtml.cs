using System.Globalization;
using System.Text.RegularExpressions;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>KPI confirmation: the newest pilot with two-sided signatures and data-driven auto acceptance.</summary>
public sealed partial class KpiModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>The newest pilot, or <c>null</c> when none exists.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>CSV file with the metrics exported from the customer's system.</summary>
    [BindProperty]
    public IFormFile? CsvFile { get; set; }

    /// <summary>Pasted CSV content, used when there is no file.</summary>
    [BindProperty]
    public string? CsvText { get; set; }

    /// <summary>Threshold agreed for the KPI, as typed by the user.</summary>
    [BindProperty]
    public string? ThresholdInput { get; set; }

    /// <summary>Comparison direction of the threshold, as chosen by the user.</summary>
    [BindProperty]
    public string? DirectionInput { get; set; }

    /// <summary>Threshold taken from the wording of the agreed KPI, shown as a hint.</summary>
    public decimal? SuggestedThreshold { get; private set; }

    /// <summary>Human label of the fact source.</summary>
    public static string SourceLabel(KpiFactSource source) => source switch
    {
        KpiFactSource.Csv => "CSV-файл",
        KpiFactSource.Api => "API системы заказчика",
        KpiFactSource.Manual => "ручной ввод",
        _ => "не импортирован",
    };

    /// <summary>Comparison sign of the agreed threshold.</summary>
    public static string DirectionLabel(KpiDirection direction) => direction == KpiDirection.AtMost ? "≤" : "≥";

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        // The actionable pilot first: the one waiting for signatures is what the screen is for.
        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(p => p.Id == requested, cancellationToken)
            : await db.Pilots
                .Where(p => p.Status == PilotStatus.Running)
                .OrderByDescending(p => p.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken)
              ?? await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);

        if (Pilot is not null && SuggestThreshold(Pilot.Kpi) is { } suggested)
        {
            SuggestedThreshold = suggested;
        }
    }

    /// <summary>Imports the KPI fact from a CSV file or the pasted CSV text and compares it to the threshold.</summary>
    public async Task<IActionResult> OnPostImportAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is null || pilot.Status == PilotStatus.Draft)
        {
            return RedirectToPage("/Test/Kpi", new { pilotId = id });
        }

        string? csv = CsvText;
        if (CsvFile is { Length: > 0 })
        {
            await using var stream = CsvFile.OpenReadStream();
            using var reader = new StreamReader(stream);
            csv = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(csv) || !TryParseKpiValue(csv, out var value))
        {
            TempData["KpiImportError"] = "В файле или тексте CSV не найдено числового значения метрики.";
            return RedirectToPage("/Test/Kpi", new { pilotId = id });
        }

        var now = DateTime.UtcNow;
        pilot.ImportKpiFact(value, KpiFactSource.Csv, now);
        if (TryParseNumber(ThresholdInput, out var threshold))
        {
            pilot.SetKpiThreshold(threshold, ParseDirection(DirectionInput), now);
        }

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Kpi", new { pilotId = id });
    }

    /// <summary>
    /// Auto acceptance by data: both signatures are set from the imported metrics when the fact meets
    /// the agreed threshold, instead of collecting the signatures manually.
    /// </summary>
    public async Task<IActionResult> OnPostAutoAcceptAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running && pilot.IsKpiReached)
        {
            pilot.AutoAcceptKpi(DateTime.UtcNow);
            await CompleteAsync(pilot, cancellationToken);
        }

        return RedirectToPage("/Test/Kpi", new { pilotId = id });
    }

    /// <summary>The customer signs the KPI result.</summary>
    public async Task<IActionResult> OnPostCustomerAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.ConfirmByCustomer(DateTime.UtcNow);
            await CompleteAsync(pilot, cancellationToken);
        }

        return RedirectToPage("/Test/Kpi", new { pilotId = id });
    }

    /// <summary>The executor signs the KPI result.</summary>
    public async Task<IActionResult> OnPostExecutorAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.ConfirmByExecutor(DateTime.UtcNow);
            await CompleteAsync(pilot, cancellationToken);
        }

        return RedirectToPage("/Test/Kpi", new { pilotId = id });
    }

    /// <summary>KPI not reached: the pilot fails and the held escrow goes back to the customer.</summary>
    public async Task<IActionResult> OnPostFailAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is not null && pilot.Status == PilotStatus.Running)
        {
            pilot.Fail(DateTime.UtcNow);
            var escrow = await db.Escrows.FirstOrDefaultAsync(
                e => e.PilotId == id && e.Status == EscrowStatus.Held, cancellationToken);
            if (escrow is not null)
            {
                escrow.Refund(DateTime.UtcNow);
            }
            else
            {
                // Деньги уже выплачены исполнителю или спорят: возврат покрывает гарантийный фонд.
                var paidEscrow = await db.Escrows.FirstOrDefaultAsync(e => e.PilotId == id, cancellationToken);
                if (paidEscrow is not null)
                {
                    await GuaranteeFundService.CoverFailureAsync(db, configuration, pilot, paidEscrow.AmountKopecks, cancellationToken);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Kpi", new { pilotId = id });
    }

    private static readonly Regex PercentPattern = new(@"(\d+(?:[.,]\d+)?)\s*%", RegexOptions.Compiled);

    /// <summary>Picks the threshold number from the agreed KPI wording, if there is one.</summary>
    public static decimal? SuggestThreshold(string kpi)
    {
        var match = PercentPattern.Match(kpi);
        return match.Success && TryParseNumber(match.Groups[1].Value, out var value) ? value : null;
    }

    /// <summary>Finds the metric value in a CSV text: the last numeric cell of the first line with a number.</summary>
    private static bool TryParseKpiValue(string csv, out decimal value)
    {
        foreach (var rawLine in csv.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            var cells = line.Split(';', '\t', '|');
            for (var index = cells.Length - 1; index >= 0; index--)
            {
                if (TryParseNumber(cells[index], out value))
                {
                    return true;
                }
            }
        }

        value = 0;
        return false;
    }

    /// <summary>Parses a decimal written with a comma or a dot; the spaces are thousands separators.</summary>
    private static bool TryParseNumber(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().TrimEnd('%').Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
        if (normalized.Length == 0)
        {
            return false;
        }

        normalized = normalized.Contains(',') && normalized.Contains('.')
            ? normalized.Replace(".", string.Empty).Replace(',', '.')
            : normalized.Replace(',', '.');

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static KpiDirection ParseDirection(string? direction) =>
        string.Equals(direction, "atmost", StringComparison.OrdinalIgnoreCase) || direction == "≤"
            ? KpiDirection.AtMost
            : KpiDirection.AtLeast;

    /// <summary>
    /// Once both sides signed, the confirmed case is written into the executor's profile exactly once
    /// and the post-pilot report is published: the reputation is built from confirmed results, never
    /// from reviews.
    /// </summary>
    private async Task CompleteAsync(Pilot pilot, CancellationToken cancellationToken)
    {
        if (pilot.Status == PilotStatus.Confirmed)
        {
            await PilotReportPublisher.PublishAsync(db, pilot, DateTime.UtcNow, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
