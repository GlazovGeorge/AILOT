using System.Data;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Jobs;

/// <summary>
/// Единственный воркер очереди — опрашивает раз в 5 секунд, захватывает свободную запись
/// атомарно (<c>FOR UPDATE SKIP LOCKED</c>, чтобы второй воркер, если он когда-нибудь появится,
/// не взял ту же строку), выполняет один обработчик за раз. Пока очередь пуста, тем же тактом
/// подчищает файлы результата старше срока хранения.
/// </summary>
internal sealed class BackgroundJobWorker(IServiceScopeFactory scopeFactory, ILogger<BackgroundJobWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var claimedAndRan = await TryRunNextAsync(stoppingToken);
                if (!claimedAndRan)
                {
                    await CleanupExpiredFilesAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка воркера фоновых операций.");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task<bool> TryRunNextAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();

        var claimed = await ClaimNextAsync(db, stoppingToken);
        if (claimed is null)
        {
            return false;
        }

        var (jobId, type, parametersJson, authorUserId) = claimed.Value;
        var handler = scope.ServiceProvider.GetServices<IJobHandler>().FirstOrDefault(h => h.Type == type);
        if (handler is null)
        {
            await FailAsync(db, jobId, $"Неизвестный тип операции «{type}».", stoppingToken);
            return true;
        }

        try
        {
            var context = new BackgroundJobRunContext(jobId, parametersJson, authorUserId);
            var resultFileName = await handler.RunAsync(
                context, (progress, ct) => ReportProgressAsync(jobId, progress, ct), stoppingToken);
            await CompleteAsync(db, jobId, resultFileName, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Фоновая операция {JobId} ({Type}) завершилась ошибкой.", jobId, type);
            // UI показывает только сообщение, без стека — читателю карточки нужна причина,
            // не трассировка; полная ошибка остаётся в логе строкой выше.
            await FailAsync(db, jobId, ex.Message, stoppingToken);
        }

        return true;
    }

    // Обычный EF LINQ здесь не выразит «взять свободную строку и тут же пометить её занятой одной
    // операцией» — только сырой SQL (FOR UPDATE SKIP LOCKED внутри UPDATE ... RETURNING).
    private static async Task<(int JobId, string Type, string Parameters, string AuthorUserId)?> ClaimNextAsync(
        MarketDbContext db, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE "BackgroundJobs"
            SET "Status" = 'Running', "StartedAtUtc" = (now() AT TIME ZONE 'utc')
            WHERE "Id" = (
                SELECT "Id" FROM "BackgroundJobs"
                WHERE "Status" = 'Queued'
                ORDER BY "QueuedAtUtc"
                FOR UPDATE SKIP LOCKED
                LIMIT 1
            )
            RETURNING "Id", "Type", "Parameters", "AuthorUserId";
            """;

        (int, string, string, string)? claimed = null;
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            if (await reader.ReadAsync(cancellationToken))
            {
                claimed = (reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return claimed;
    }

    private static async Task CompleteAsync(
        MarketDbContext db, int jobId, string? resultFileName, CancellationToken cancellationToken)
    {
        var job = await db.BackgroundJobs.FirstAsync(j => j.Id == jobId, cancellationToken);
        job.Status = BackgroundJobStatus.Done;
        job.Progress = 100;
        job.FinishedAtUtc = DateTime.UtcNow;
        job.ResultFileName = resultFileName;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task FailAsync(MarketDbContext db, int jobId, string error, CancellationToken cancellationToken)
    {
        var job = await db.BackgroundJobs.FirstAsync(j => j.Id == jobId, cancellationToken);
        job.Status = BackgroundJobStatus.Failed;
        job.FinishedAtUtc = DateTime.UtcNow;
        job.Error = error;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ReportProgressAsync(int jobId, int progress, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();
        var job = await db.BackgroundJobs.FirstAsync(j => j.Id == jobId, cancellationToken);
        job.Progress = Math.Clamp(progress, 0, 100);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task CleanupExpiredFilesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketDbContext>();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<JobFilesOptions>>().Value;
        var cutoff = DateTime.UtcNow.AddDays(-options.RetentionDays);

        var expired = await db.BackgroundJobs
            .Where(j => j.ResultFileName != null && j.FinishedAtUtc != null && j.FinishedAtUtc < cutoff)
            .ToListAsync(cancellationToken);
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var job in expired)
        {
            var path = Path.Combine(options.FilesRoot, job.ResultFileName!);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            job.ResultFileName = null;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
