using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// A/B pilot: two or more variants of the same solution with their measured KPI. The screen compares
/// the variants by the agreed direction of the pilot KPI and shows the winner and the gap.
/// </summary>
public sealed class ExperimentModel(AilotDbContext db, IConfiguration configuration) : PageModel
{
    /// <summary>Pilot of the experiment, if any.</summary>
    public Pilot? Pilot { get; private set; }

    /// <summary>Measured variants of the pilot.</summary>
    public IReadOnlyList<PilotVariant> Variants { get; private set; } = [];

    /// <summary>Variant with the best KPI, if there are variants.</summary>
    public PilotVariant? Winner { get; private set; }

    /// <summary>Gap between the best and the worst variant, percent.</summary>
    public decimal GapPercent { get; private set; }

    /// <summary>Direction of the KPI comparison, taken from the pilot threshold.</summary>
    public KpiDirection Direction => Pilot?.KpiThresholdDirection ?? KpiDirection.AtLeast;

    /// <summary>Maximum number of variants of one pilot, a platform setting.</summary>
    public int MaxVariants { get; private set; } = 4;

    /// <summary>Name of a new variant.</summary>
    [BindProperty]
    public string VariantName { get; set; } = string.Empty;

    /// <summary>Description of a new variant.</summary>
    [BindProperty]
    public string VariantDescription { get; set; } = string.Empty;

    /// <summary>KPI value of a new variant, as typed by the user.</summary>
    [BindProperty]
    public string VariantKpiValue { get; set; } = string.Empty;

    /// <summary>Sample size of a new variant.</summary>
    [BindProperty]
    public int VariantSampleSize { get; set; }

    public async Task OnGetAsync(Guid? pilotId, CancellationToken cancellationToken)
    {
        MaxVariants = configuration.GetValue("Platform:ExperimentMaxVariants", 4);
        Pilot = pilotId is { } requested
            ? await db.Pilots.FirstOrDefaultAsync(p => p.Id == requested, cancellationToken)
            : await PickDefaultPilotAsync(cancellationToken);
        await LoadVariantsAsync(cancellationToken);
    }

    /// <summary>Adds a variant to the pilot of the experiment.</summary>
    public async Task<IActionResult> OnPostAddAsync(Guid id, CancellationToken cancellationToken)
    {
        var pilot = await db.Pilots.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (pilot is null)
        {
            return RedirectToPage("/Test/Experiment");
        }

        var existing = await db.PilotVariants.CountAsync(variant => variant.PilotId == id, cancellationToken);
        var maxVariants = configuration.GetValue("Platform:ExperimentMaxVariants", 4);
        var name = VariantName.Trim();
        TryParseNumber(VariantKpiValue, out var kpiValue);
        if (existing < maxVariants
            && name.Length > 0
            && !await db.PilotVariants.AnyAsync(variant => variant.PilotId == id && variant.Name == name, cancellationToken))
        {
            db.PilotVariants.Add(new PilotVariant(
                id,
                name,
                VariantDescription ?? string.Empty,
                kpiValue,
                VariantSampleSize,
                DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Experiment", new { pilotId = id });
    }

    /// <summary>Records a new measurement of a variant.</summary>
    public async Task<IActionResult> OnPostUpdateAsync(Guid variantId, string? measurementValue, int measurementSampleSize, CancellationToken cancellationToken)
    {
        var variant = await db.PilotVariants.FirstOrDefaultAsync(item => item.Id == variantId, cancellationToken);
        if (variant is not null)
        {
            TryParseNumber(measurementValue, out var value);
            variant.UpdateMeasurement(value, measurementSampleSize, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            return RedirectToPage("/Test/Experiment", new { pilotId = variant.PilotId });
        }

        return RedirectToPage("/Test/Experiment");
    }

    /// <summary>Removes a variant from the pilot.</summary>
    public async Task<IActionResult> OnPostRemoveAsync(Guid variantId, CancellationToken cancellationToken)
    {
        var variant = await db.PilotVariants.FirstOrDefaultAsync(item => item.Id == variantId, cancellationToken);
        if (variant is not null)
        {
            var pilotId = variant.PilotId;
            db.PilotVariants.Remove(variant);
            await db.SaveChangesAsync(cancellationToken);
            return RedirectToPage("/Test/Experiment", new { pilotId });
        }

        return RedirectToPage("/Test/Experiment");
    }

    private async Task LoadVariantsAsync(CancellationToken cancellationToken)
    {
        if (Pilot is null)
        {
            return;
        }

        Variants = await db.PilotVariants
            .Where(variant => variant.PilotId == Pilot.Id)
            .OrderBy(variant => variant.Name)
            .ToListAsync(cancellationToken);
        Winner = PilotVariant.Best(Variants, Direction);
        if (Winner is not null && Variants.Count > 1)
        {
            var worst = Direction == KpiDirection.AtMost
                ? Variants.OrderByDescending(variant => variant.KpiValue).First()
                : Variants.OrderBy(variant => variant.KpiValue).First();
            GapPercent = worst.KpiValue == 0
                ? 0
                : Math.Round((Winner.KpiValue - worst.KpiValue) / worst.KpiValue * 100, 1);
        }
    }

    /// <summary>Parses a KPI number written with a dot or a comma, as the browser sends it.</summary>
    private static bool TryParseNumber(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().Replace(" ", string.Empty).Replace("\u00A0", string.Empty);
        normalized = normalized.Contains(',') && normalized.Contains('.')
            ? normalized.Replace(".", string.Empty).Replace(',', '.')
            : normalized.Replace(',', '.');
        return decimal.TryParse(
            normalized,
            System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }

    private async Task<Pilot?> PickDefaultPilotAsync(CancellationToken cancellationToken) =>        await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Running)
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots
            .Where(pilot => pilot.Status == PilotStatus.Confirmed)
            .OrderByDescending(pilot => pilot.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken)
        ?? await db.Pilots.OrderByDescending(pilot => pilot.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
}
