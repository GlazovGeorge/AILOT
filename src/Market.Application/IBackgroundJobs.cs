using Market.Domain;

namespace Market.Application;

/// <summary>
/// Очередь фоновых операций — постановка задачи и чтение её состояния для экрана консоли
/// «Система → Фоновые операции». Реализация (воркер, обработчики) — в
/// <c>Market.Infrastructure</c>.
/// </summary>
public interface IBackgroundJobs
{
    /// <summary>
    /// Ставит операцию в очередь. <paramref name="parameters"/> сериализуется в JSON —
    /// без персональных данных, только то, что нужно обработчику для повторного запуска.
    /// </summary>
    Task<int> EnqueueAsync(string type, object parameters, string authorUserId, CancellationToken cancellationToken);

    /// <summary>Страница операций, свежие сверху.</summary>
    Task<Paged<BackgroundJobItem>> ListAsync(int page, CancellationToken cancellationToken);

    /// <summary>Страница операций одного из перечисленных типов — например, только отчёты.</summary>
    Task<Paged<BackgroundJobItem>> ListByTypesAsync(
        IReadOnlyCollection<string> types, int page, CancellationToken cancellationToken);

    /// <summary>Одна операция для проверки прав на скачивание файла результата.</summary>
    Task<BackgroundJobItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Число операций автора в очереди или в работе — для счётчика верхней панели консоли.</summary>
    Task<int> GetActiveCountForUserAsync(string authorUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Ставит завершившуюся с ошибкой операцию в очередь заново, с теми же параметрами.
    /// <c>false</c> — операции нет или она не в состоянии <see cref="BackgroundJobStatus.Failed"/>.
    /// </summary>
    Task<bool> RetryAsync(int id, string actingUserId, CancellationToken cancellationToken);
}

/// <summary>Строка списка операций консоли.</summary>
public sealed record BackgroundJobItem(
    int Id, string Type, BackgroundJobStatus Status, int Progress, DateTime QueuedAtUtc,
    DateTime? StartedAtUtc, DateTime? FinishedAtUtc, string AuthorUserId, string AuthorName,
    string? ResultFileName, string? Error);
