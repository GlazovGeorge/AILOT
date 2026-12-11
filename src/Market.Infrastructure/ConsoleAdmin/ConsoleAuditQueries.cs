using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.ConsoleAdmin;

/// <inheritdoc cref="IConsoleAuditQueries"/>
internal sealed class ConsoleAuditQueries(MarketDbContext db, IAuditLog auditLog) : IConsoleAuditQueries
{
    public async Task<ConsoleAuditPage> ListAsync(
        ConsoleAuditFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.AuditEntries.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.UserName))
        {
            var pattern = "%" + EscapeLike(filter.UserName.Trim()) + "%";
            query = query.Where(e => EF.Functions.ILike(e.UserName, pattern, @"\"));
        }

        if (!string.IsNullOrWhiteSpace(filter.ObjectType))
        {
            query = query.Where(e => e.ObjectType == filter.ObjectType);
        }

        if (filter.DateFrom is { } from)
        {
            var fromUtc = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(e => e.CreatedAtUtc >= fromUtc);
        }

        if (filter.DateTo is { } to)
        {
            var toExclusiveUtc = DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            query = query.Where(e => e.CreatedAtUtc < toExclusiveUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var page = Math.Max(pageNumber, 1);
        var rows = await query
            .OrderByDescending(e => e.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new ConsoleAuditItem(
                e.Id, e.CreatedAtUtc, e.UserName, e.Action, e.ObjectType, e.ObjectId, e.Description))
            .ToListAsync(cancellationToken);

        return new ConsoleAuditPage(rows, totalCount);
    }

    public async Task<IReadOnlyList<string>> ListObjectTypesAsync(CancellationToken cancellationToken) =>
        await db.AuditEntries.AsNoTracking()
            .Select(e => e.ObjectType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync(cancellationToken);

    public async Task<int> ClearBeforeAsync(
        DateOnly beforeDate, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var beforeUtc = DateTime.SpecifyKind(beforeDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var deletedCount = await db.AuditEntries
            .Where(e => e.CreatedAtUtc < beforeUtc)
            .ExecuteDeleteAsync(cancellationToken);

        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "AuditClear", "AuditEntry", null,
                $"Лог очищен до {beforeDate:dd.MM.yyyy}, удалено записей: {deletedCount}"),
            cancellationToken);

        return deletedCount;
    }

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
