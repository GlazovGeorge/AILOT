namespace Market.Application;

/// <summary>
/// Обработчик одного типа фоновой операции — воркер выбирает его по <see cref="Type"/> среди
/// всех зарегистрированных в DI. <b>Обязан быть идемпотентным:</b> при неаккуратной остановке
/// приложения зависшая запись <c>Running</c> при следующем старте возвращается в
/// <c>Queued</c> и запускается заново с теми же параметрами — повторный запуск не
/// должен давать задвоенный результат.
/// </summary>
public interface IJobHandler
{
    /// <summary>Ключ типа операции — соответствует <c>BackgroundJob.Type</c> в очереди.</summary>
    string Type { get; }

    /// <summary>
    /// Право консоли, нужное для скачивания файла результата этой операции — отдельно от права
    /// на постановку/повтор (<c>jobs.retry</c>): выполнить общий noop может любой сотрудник с
    /// доступом к разделу, а результат работы может быть чувствительным (отчёт, выгрузка).
    /// </summary>
    string RequiredPermissionKey { get; }

    /// <summary>
    /// Выполняет операцию. <paramref name="reportProgressAsync"/> — необязательные промежуточные
    /// отметки 0–100, воркер пишет их в БД без ожидания завершения. Файл результата (если есть)
    /// обработчик сохраняет сам в каталог из <c>JobFilesOptions</c> под именем, которое отдаёт
    /// в возврате.
    /// </summary>
    Task<string?> RunAsync(
        BackgroundJobRunContext context, Func<int, CancellationToken, Task> reportProgressAsync,
        CancellationToken cancellationToken);
}

/// <summary>Снимок операции, доступный обработчику при запуске.</summary>
public sealed record BackgroundJobRunContext(int JobId, string ParametersJson, string AuthorUserId);
