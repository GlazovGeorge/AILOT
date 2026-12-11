namespace Market.Application;

/// <summary>
/// Чтение и очистка журнала действий (<see cref="IAuditLog"/> пишет, это читает). Записи не
/// редактируются — экран консоли только показывает и, отдельным правом, очищает старое.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IConsoleAuditQueries
{
    /// <summary>Страница записей по фильтру, от новых к старым.</summary>
    Task<ConsoleAuditPage> ListAsync(
        ConsoleAuditFilter filter, int pageNumber, int pageSize, CancellationToken cancellationToken);

    /// <summary>Типы объектов, встречающиеся в журнале — для выпадающего списка фильтра.</summary>
    Task<IReadOnlyList<string>> ListObjectTypesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет записи старше <paramref name="beforeDate"/> (не «всё в ноль») и сама пишет в
    /// журнал итог очистки. Возвращает число удалённых строк.
    /// </summary>
    Task<int> ClearBeforeAsync(
        DateOnly beforeDate, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Фильтр журнала. Пустое/<c>null</c>-поле — фильтр не применяется.</summary>
public sealed record ConsoleAuditFilter(string? UserName, string? ObjectType, DateOnly? DateFrom, DateOnly? DateTo);

/// <summary>Одна страница журнала.</summary>
public sealed record ConsoleAuditPage(IReadOnlyList<ConsoleAuditItem> Items, int TotalCount);

/// <summary>Строка журнала.</summary>
public sealed record ConsoleAuditItem(
    int Id, DateTime CreatedAtUtc, string UserName, string Action, string ObjectType, string? ObjectId, string Description);
