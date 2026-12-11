using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

internal sealed class PilotQueries(AilotDbContext db) : IPilotQueries
{
    public async Task<IReadOnlyList<PilotListItem>> ListAsync(
        string executorUserId, CancellationToken cancellationToken = default) =>
        await db.Pilots
            .Where(p => p.ExecutorUserId == executorUserId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new PilotListItem(p.Id, p.Title, p.Kpi, p.Status.ToString()))
            .ToListAsync(cancellationToken);

    public async Task<PilotDetails?> GetAsync(
        string executorUserId, Guid id, CancellationToken cancellationToken = default) =>
        await db.Pilots
            .Where(p => p.ExecutorUserId == executorUserId && p.Id == id)
            .Select(p => new PilotDetails(p.Id, p.Title, p.Kpi, p.Status.ToString(), p.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<CaseListItem>> ListCasesAsync(
        string executorUserId, CancellationToken cancellationToken = default) =>
        await db.ConfirmedCases
            .Where(c => c.ExecutorUserId == executorUserId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new CaseListItem(c.Id, c.Title, c.Result, c.Term))
            .ToListAsync(cancellationToken);
}
