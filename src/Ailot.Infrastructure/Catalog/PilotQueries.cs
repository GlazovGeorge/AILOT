using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

internal sealed class PilotQueries(AilotDbContext db) : IPilotQueries
{
    public async Task<IReadOnlyList<PilotListItem>> ListAsync(
        string executorUserId, CancellationToken cancellationToken = default)
    {
        var rows = await db.Pilots
            .Where(p => p.ExecutorUserId == executorUserId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);
        return rows.Select(p => new PilotListItem(p.Id, p.Title, p.Kpi, StatusLabel(p.Status))).ToList();
    }

    public async Task<PilotDetails?> GetAsync(
        string executorUserId, Guid id, CancellationToken cancellationToken = default)
    {
        var pilot = await db.Pilots
            .Where(p => p.ExecutorUserId == executorUserId && p.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
        return pilot is null
            ? null
            : new PilotDetails(pilot.Id, pilot.Title, pilot.Kpi, StatusLabel(pilot.Status), pilot.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<CaseListItem>> ListCasesAsync(
        string executorUserId, CancellationToken cancellationToken = default) =>
        await db.ConfirmedCases
            .Where(c => c.ExecutorUserId == executorUserId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new CaseListItem(c.Id, c.Title, c.Result, c.Term))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ConsolePilotItem>> ListAllAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await db.Pilots.OrderByDescending(p => p.CreatedAtUtc).ToListAsync(cancellationToken);
        return rows.Select(p => new ConsolePilotItem(p.Id, p.Title, p.Kpi, StatusLabel(p.Status), p.ExecutorUserId)).ToList();
    }

    public async Task<IReadOnlyList<ConsoleCaseItem>> ListAllCasesAsync(
        CancellationToken cancellationToken = default) =>
        await db.ConfirmedCases
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new ConsoleCaseItem(c.Id, c.Title, c.Result, c.Term, c.ExecutorUserId))
            .ToListAsync(cancellationToken);

    private static string StatusLabel(PilotStatus status) => status switch
    {
        PilotStatus.Draft => "Черновик",
        PilotStatus.Running => "Пилот идёт",
        PilotStatus.Confirmed => "Результат подтверждён",
        _ => status.ToString(),
    };
}
