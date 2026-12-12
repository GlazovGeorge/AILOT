using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// A/B testing of the landing pages and the messages: the two variants get the split of the visitors and
/// the conversion statistics of every variant shows the winner.
/// </summary>
public sealed class LandingAbModel(AilotDbContext db) : PageModel
{
    /// <summary>Experiments with the variant statistics.</summary>
    public IReadOnlyList<ExperimentRow> Experiments { get; private set; } = [];

    /// <summary>Name of a new experiment.</summary>
    [BindProperty]
    public string NewName { get; set; } = string.Empty;

    /// <summary>Variant A of a new experiment.</summary>
    [BindProperty]
    public string NewVariantA { get; set; } = string.Empty;

    /// <summary>Variant B of a new experiment.</summary>
    [BindProperty]
    public string NewVariantB { get; set; } = string.Empty;

    /// <summary>Kind of a new experiment: Landing or Message.</summary>
    [BindProperty]
    public string NewKind { get; set; } = nameof(AbExperimentKind.Landing);

    /// <summary>Message of the screen.</summary>
    public string? Message { get; private set; }

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Statistics of one variant.</summary>
    public sealed record VariantStats(string Variant, string Text, int Views, int Conversions, int ConversionRate);

    /// <summary>Experiment with the statistics of the variants.</summary>
    public sealed record ExperimentRow(
        AbExperiment Experiment,
        VariantStats A,
        VariantStats B,
        string Leader);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Records the view or the conversion of the variant.</summary>
    public async Task<IActionResult> OnPostEventAsync(Guid experimentId, string variant, string kind, CancellationToken cancellationToken)
    {
        var eventKind = string.Equals(kind, nameof(AbEventKind.Conversion), StringComparison.OrdinalIgnoreCase)
            ? AbEventKind.Conversion
            : AbEventKind.View;
        try
        {
            db.AbEvents.Add(new AbEvent(experimentId, variant.ToUpperInvariant(), eventKind, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = eventKind == AbEventKind.View ? "Показ варианта записан." : "Конверсия варианта записана.";
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    /// <summary>Creates the experiment with the two variants.</summary>
    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        var kind = string.Equals(NewKind, nameof(AbExperimentKind.Message), StringComparison.OrdinalIgnoreCase)
            ? AbExperimentKind.Message
            : AbExperimentKind.Landing;
        try
        {
            db.AbExperiments.Add(new AbExperiment(NewName, NewVariantA, NewVariantB, kind, DateTime.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            Message = "Эксперимент создан: показы и конверсии записываются по вариантам.";
            NewName = string.Empty;
            NewVariantA = string.Empty;
            NewVariantB = string.Empty;
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var experiments = await db.AbExperiments
            .OrderByDescending(experiment => experiment.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        var events = await db.AbEvents.ToListAsync(cancellationToken);
        Experiments = experiments
            .Select(experiment =>
            {
                var experimentEvents = events.Where(item => item.ExperimentId == experiment.Id).ToList();
                var a = Stats(experiment, experimentEvents, AbEvent.VariantA, experiment.VariantA);
                var b = Stats(experiment, experimentEvents, AbEvent.VariantB, experiment.VariantB);
                var leader = a.ConversionRate == b.ConversionRate
                    ? "пока не определён"
                    : a.ConversionRate > b.ConversionRate ? "вариант A" : "вариант B";
                return new ExperimentRow(experiment, a, b, leader);
            })
            .ToList();
    }

    private static VariantStats Stats(AbExperiment experiment, IReadOnlyList<AbEvent> events, string variant, string text)
    {
        var views = events.Count(item => item.Variant == variant && item.Kind == AbEventKind.View);
        var conversions = events.Count(item => item.Variant == variant && item.Kind == AbEventKind.Conversion);
        var rate = views == 0 ? 0 : (int)Math.Round(conversions * 100.0 / views);
        return new VariantStats(variant, text, views, conversions, rate);
    }
}
