using Market.Application;

namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Заглушка <see cref="IAuditLog"/> для тестов сервисов, которым сама запись аудита не интересна
/// (проверяют своё поведение, не журнал). Не регистрируется в DI — там настоящий
/// <see cref="AuditLogService"/>.
/// </summary>
internal sealed class NoOpAuditLog : IAuditLog
{
    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken) => Task.CompletedTask;
}
