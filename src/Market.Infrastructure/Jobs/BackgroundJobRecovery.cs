using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Возвращает в очередь операции, застрявшие в <see cref="BackgroundJobStatus.Running"/> после
/// неаккуратной остановки приложения — вызывается один раз при старте, до того как
/// <see cref="BackgroundJobWorker"/> начнёт опрос. Каждый обработчик обязан быть идемпотентным —
/// повторный запуск с теми же параметрами не должен давать задвоенный результат.
/// </summary>
public static class BackgroundJobRecovery
{
    public static async Task RequeueStuckJobsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<MarketDbContext>();
        var stuck = await db.BackgroundJobs
            .Where(j => j.Status == BackgroundJobStatus.Running)
            .ToListAsync(cancellationToken);
        if (stuck.Count == 0)
        {
            return;
        }

        foreach (var job in stuck)
        {
            job.Status = BackgroundJobStatus.Queued;
            job.StartedAtUtc = null;
            job.Progress = 0;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
