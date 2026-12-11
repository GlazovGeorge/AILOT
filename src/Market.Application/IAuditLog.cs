namespace Market.Application;

/// <summary>
/// Журнал действий консоли и кабинета. Реализация с настоящим хранением — работа отдельной
/// карточки; до неё в DI стоит no-op заглушка, вызывающая сторона может звать контракт уже сейчас.
/// </summary>
public interface IAuditLog
{
    /// <summary>Пишет одну строку журнала.</summary>
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken);
}

/// <summary>Одна запись журнала — снимок на момент действия, не ссылка на изменившийся объект.</summary>
public sealed record AuditRecord(
    string? UserId, string UserName, string Action, string ObjectType, string? ObjectId, string Description);
