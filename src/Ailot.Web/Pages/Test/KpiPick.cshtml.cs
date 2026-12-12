using System.Globalization;
using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// AI selection of the KPI for the task: the keyword buckets propose the metrics with the baseline method
/// and the target hint; the chosen metric is applied to the pilot with one button. The AI model is not
/// connected in the prototype.
/// </summary>
public sealed class KpiPickModel(AilotDbContext db) : PageModel
{
    /// <summary>Tasks the KPI is picked for.</summary>
    [BindProperty]
    public string BriefInput { get; set; } = string.Empty;

    /// <summary>Suggested metrics of the last run.</summary>
    public IReadOnlyList<KpiPicker.Suggestion> Suggestions { get; private set; } = [];

    /// <summary>Pilots the metric can be applied to.</summary>
    public IReadOnlyList<Pilot> Pilots { get; private set; } = [];

    /// <summary>Chosen metric to apply.</summary>
    [BindProperty]
    public string Metric { get; set; } = string.Empty;

    /// <summary>Unit of the chosen metric.</summary>
    [BindProperty]
    public string MetricUnit { get; set; } = string.Empty;

    /// <summary>Chosen pilot.</summary>
    [BindProperty]
    public string SelectedPilotId { get; set; } = string.Empty;

    /// <summary>Agreed threshold value, as typed.</summary>
    [BindProperty]
    public string ThresholdValueInput { get; set; } = string.Empty;

    /// <summary>Direction of the threshold, AtLeast or AtMost.</summary>
    [BindProperty]
    public string Direction { get; set; } = nameof(KpiDirection.AtLeast);

    /// <summary>Report of the last applied metric.</summary>
    public string? AppliedMessage { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        BriefInput = "Нужен разбор входящих обращений: долгий ответ клиенту, менеджеры перегружены.";
        await LoadPilotsAsync(cancellationToken);
    }

    /// <summary>Proposes the metrics for the task description.</summary>
    public async Task<IActionResult> OnPostSuggestAsync(CancellationToken cancellationToken)
    {
        await LoadPilotsAsync(cancellationToken);
        Suggestions = KpiPicker.Suggest(BriefInput);
        return Page();
    }

    /// <summary>Applies the chosen metric to the pilot as the agreed KPI threshold.</summary>
    public async Task<IActionResult> OnPostApplyAsync(Guid pilotId, CancellationToken cancellationToken)
    {
        await LoadPilotsAsync(cancellationToken);
        Suggestions = KpiPicker.Suggest(BriefInput);
        var pilot = await db.Pilots.FirstOrDefaultAsync(item => item.Id == pilotId, cancellationToken);
        if (pilot is null)
        {
            Error = "Пилот не найден.";
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Metric))
        {
            Error = "Выберите метрику.";
            return Page();
        }

        var normalized = ThresholdValueInput.Replace(',', '.').Trim();
        if (!decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var threshold)
            || threshold <= 0)
        {
            Error = "Пороговое значение KPI должно быть положительным числом, например 30 или 1.5.";
            return Page();
        }

        var direction = string.Equals(Direction, nameof(KpiDirection.AtMost), StringComparison.OrdinalIgnoreCase)
            ? KpiDirection.AtMost
            : KpiDirection.AtLeast;
        pilot.SetKpiThreshold(threshold, direction, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        AppliedMessage = $"К пилоту «{pilot.Title}» применена метрика «{Metric}»: порог {threshold.ToString(CultureInfo.InvariantCulture)} {MetricUnit} " +
            (direction == KpiDirection.AtLeast ? "(не ниже)" : "(не выше)") + ".";
        return Page();
    }

    private async Task LoadPilotsAsync(CancellationToken cancellationToken)
    {
        Pilots = await db.Pilots
            .OrderBy(pilot => pilot.Status)
            .ThenByDescending(pilot => pilot.CreatedAtUtc)
            .Take(12)
            .ToListAsync(cancellationToken);
    }
}
