using Ailot.Application;
using Ailot.Infrastructure.Persistence;

namespace Ailot.Infrastructure.ConsoleAdmin;

/// <inheritdoc cref="IAuditLog"/>
internal sealed class AuditLogService(AilotDbContext db) : IAuditLog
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
