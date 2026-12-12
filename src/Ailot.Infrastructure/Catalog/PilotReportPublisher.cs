using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Publishes the post-pilot report of a confirmed pilot: the report is created once, linked to the
/// confirmed case of the executor and therefore shows up in the executor's profile and in the public
/// library of cases. Idempotent: an existing report is returned as is.
/// </summary>
public static class PilotReportPublisher
{
    public static async Task<PilotReport?> PublishAsync(
        AilotDbContext db,
        Pilot pilot,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (pilot.Status != PilotStatus.Confirmed)
        {
            return null;
        }

        var existing = await db.PilotReports
            .FirstOrDefaultAsync(report => report.PilotId == pilot.Id, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var confirmedCase = await db.ConfirmedCases
            .FirstOrDefaultAsync(item => item.ExecutorUserId == pilot.ExecutorUserId && item.Title == pilot.Title, cancellationToken);
        if (confirmedCase is null)
        {
            confirmedCase = new ConfirmedCase(pilot.Title, pilot.Kpi, "по пилоту", pilot.ExecutorUserId, nowUtc);
            db.ConfirmedCases.Add(confirmedCase);
        }

        var baseline = string.IsNullOrWhiteSpace(pilot.Baseline) ? "не замерен" : pilot.Baseline;
        var conclusion = $"Пилот «{pilot.Title}» завершён: KPI «{pilot.Kpi}» подтверждён обеими сторонами. "
            + $"Baseline до пилота: {baseline}. "
            + "Отчёт опубликован в профиль исполнителя и в библиотеку подтверждённых кейсов.";
        var report = new PilotReport(
            pilot.Id,
            pilot.Title,
            baseline,
            pilot.Kpi,
            conclusion,
            pilot.CustomerConfirmedAtUtc ?? nowUtc,
            pilot.ExecutorConfirmedAtUtc ?? nowUtc,
            confirmedCase.Id,
            nowUtc);

        db.PilotReports.Add(report);
        return report;
    }
}
