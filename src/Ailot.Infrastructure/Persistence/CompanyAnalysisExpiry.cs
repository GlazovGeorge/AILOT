using Ailot.Application;
using Ailot.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Persistence;

/// <inheritdoc cref="ICompanyAnalysisExpiry"/>
internal sealed class CompanyAnalysisExpiry(AilotDbContext db) : ICompanyAnalysisExpiry
{
    public async Task<int> DeleteExpiredAsync(int maxRows, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxRows, 1);

        var now = DateTime.UtcNow;

        // Two steps on purpose: the identifier list is bounded first, then the delete removes exactly
        // those rows. One "DELETE ... WHERE ExpiresAtUtc < now" with no bound could remove a whole
        // table in one transaction; the identifier list is what makes the pass cheap and predictable.
        var expiredIds = await db.CompanyAnalyses
            .Where(x => x.ExpiresAtUtc < now)
            .OrderBy(x => x.ExpiresAtUtc)
            .Select(x => x.Id)
            .Take(maxRows)
            .ToListAsync(cancellationToken);

        var deleted = 0;
        if (expiredIds.Count > 0)
        {
            deleted = await db.CompanyAnalyses.Where(x => expiredIds.Contains(x.Id)).ExecuteDeleteAsync(cancellationToken);
        }

        // Guest funnel reports are temporary until the buyer explicitly claims them. Never remove an
        // already claimed report, even if it was claimed concurrently after this bounded selection.
        var remaining = maxRows - deleted;
        if (remaining > 0)
        {
            var pendingIds = await db.BuyerAnalystReports.Where(x => x.UserId == null && x.PendingExpiresAtUtc <= now)
                .OrderBy(x => x.PendingExpiresAtUtc).Select(x => x.Id).Take(remaining).ToListAsync(cancellationToken);
            if (pendingIds.Count > 0)
                deleted += await db.BuyerAnalystReports.Where(x => pendingIds.Contains(x.Id) && x.UserId == null && x.PendingExpiresAtUtc <= now)
                    .ExecuteDeleteAsync(cancellationToken);
        }

        // A concurrent sweep may have deleted a row between the two steps; the pass reports what
        // actually left the table and the next idle pass removes the rest.
        return deleted;
    }
}
