using Market.Application;
using Market.Infrastructure.Persistence;

namespace Market.Infrastructure.ConsoleAdmin;

/// <inheritdoc cref="IAuditLog"/>
internal sealed class AuditLogService(MarketDbContext db) : IAuditLog
{
    public async Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        db.AuditEntries.Add(new AuditEntry
        {
            UserId = record.UserId,
            UserName = record.UserName,
            Action = record.Action,
            ObjectType = record.ObjectType,
            ObjectId = record.ObjectId,
            Description = record.Description,
            CreatedAtUtc = DateTime.UtcNow,
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
