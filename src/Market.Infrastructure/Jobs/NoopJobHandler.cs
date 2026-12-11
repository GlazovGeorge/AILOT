using Market.Application;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Пробный обработчик для приёмки очереди — ничего не делает, кроме короткой паузы
/// и записи файла-квитанции. Настоящие обработчики — отдельные будущие карточки, не эта.
/// </summary>
internal sealed class NoopJobHandler(IOptions<JobFilesOptions> options) : IJobHandler
{
    public string Type => "noop";

    public string RequiredPermissionKey => ConsolePermissions.JobsRetry;

    public async Task<string?> RunAsync(
        BackgroundJobRunContext context, Func<int, CancellationToken, Task> reportProgressAsync,
        CancellationToken cancellationToken)
    {
        await reportProgressAsync(50, cancellationToken);
        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        await reportProgressAsync(100, cancellationToken);

        var fileName = $"noop-{context.JobId}.txt";
        Directory.CreateDirectory(options.Value.FilesRoot);
        var path = Path.Combine(options.Value.FilesRoot, fileName);
        await File.WriteAllTextAsync(
            path, $"Пробная операция #{context.JobId} выполнена {DateTime.UtcNow:O} UTC.", cancellationToken);

        return fileName;
    }
}
