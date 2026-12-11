using Market.Application;
using Market.Domain;
using Market.Infrastructure.Jobs;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Infrastructure.Tests.Jobs;

/// <summary>
/// Юнит-тест захвата и перевода статусов очереди фоновых операций — поднимает
/// <see cref="BackgroundJobWorker"/> напрямую (не через полный DI веб-приложения) над тем же
/// тестовым PostgreSQL, что и остальные тесты инфраструктуры.
/// </summary>
public class BackgroundJobWorkerTests : InfrastructureTestBase
{
    [Fact]
    public async Task ExecuteAsync_QueuedJob_ClaimsRunsAndCompletesWithResultFile()
    {
        var jobId = await SeedQueuedJobAsync("stub");
        var stub = new StubJobHandler();

        using var worker = CreateWorker(stub);
        await worker.StartAsync(CancellationToken.None);
        var job = await WaitForTerminalStatusAsync(jobId);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(BackgroundJobStatus.Done, job.Status);
        Assert.Equal(100, job.Progress);
        Assert.NotNull(job.StartedAtUtc);
        Assert.NotNull(job.FinishedAtUtc);
        Assert.Equal("stub-result.txt", job.ResultFileName);
        Assert.True(stub.WasInvoked);
    }

    [Fact]
    public async Task ExecuteAsync_HandlerThrows_MarksFailedWithoutStackTrace()
    {
        var jobId = await SeedQueuedJobAsync("stub");
        var stub = new StubJobHandler { ThrowMessage = "Не удалось прочитать источник." };

        using var worker = CreateWorker(stub);
        await worker.StartAsync(CancellationToken.None);
        var job = await WaitForTerminalStatusAsync(jobId);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(BackgroundJobStatus.Failed, job.Status);
        Assert.Equal("Не удалось прочитать источник.", job.Error);
        Assert.DoesNotContain("at Market.Infrastructure", job.Error);
    }

    [Fact]
    public async Task RequeueStuckJobsAsync_RunningJob_ReturnsToQueued()
    {
        await using (var db = TestDbContextFactory.Create())
        {
            db.BackgroundJobs.Add(new BackgroundJob
            {
                Type = "stub",
                Status = BackgroundJobStatus.Running,
                Parameters = "{}",
                Progress = 40,
                QueuedAtUtc = DateTime.UtcNow.AddMinutes(-5),
                StartedAtUtc = DateTime.UtcNow.AddMinutes(-2),
                AuthorUserId = "author-1",
            });
            await db.SaveChangesAsync(CancellationToken.None);
        }

        var services = new ServiceCollection();
        services.AddDbContext<MarketDbContext>(o => o.UseNpgsql(TestDbContextFactory.ConnectionString));
        await using var provider = services.BuildServiceProvider();
        await using (var scope = provider.CreateAsyncScope())
        {
            await BackgroundJobRecovery.RequeueStuckJobsAsync(scope.ServiceProvider, CancellationToken.None);
        }

        await using var check = TestDbContextFactory.Create();
        var job = await check.BackgroundJobs.AsNoTracking().SingleAsync(CancellationToken.None);
        Assert.Equal(BackgroundJobStatus.Queued, job.Status);
        Assert.Null(job.StartedAtUtc);
        Assert.Equal(0, job.Progress);
    }

    private static async Task<int> SeedQueuedJobAsync(string type)
    {
        await using var db = TestDbContextFactory.Create();
        var job = new BackgroundJob
        {
            Type = type,
            Status = BackgroundJobStatus.Queued,
            Parameters = "{}",
            QueuedAtUtc = DateTime.UtcNow,
            AuthorUserId = "author-1",
        };
        db.BackgroundJobs.Add(job);
        await db.SaveChangesAsync(CancellationToken.None);
        return job.Id;
    }

    private static BackgroundJobWorker CreateWorker(IJobHandler handler)
    {
        var services = new ServiceCollection();
        services.AddDbContext<MarketDbContext>(o => o.UseNpgsql(TestDbContextFactory.ConnectionString));
        services.Configure<JobFilesOptions>(o => o.FilesRoot = Path.Combine(Path.GetTempPath(), "market2-job-tests"));
        services.AddSingleton(handler);
        var provider = services.BuildServiceProvider();
        return new BackgroundJobWorker(provider.GetRequiredService<IServiceScopeFactory>(), NullLogger<BackgroundJobWorker>.Instance);
    }

    // Захват (FOR UPDATE SKIP LOCKED) происходит на первом же витке цикла воркера, до первой
    // паузы в 5 секунд (см. BackgroundJobWorker.PollInterval) — опрос раз в 100 мс достаточен,
    // не завязан на этот таймаут воркера.
    private static async Task<BackgroundJob> WaitForTerminalStatusAsync(int jobId)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            await using var db = TestDbContextFactory.Create();
            var job = await db.BackgroundJobs.AsNoTracking().SingleAsync(j => j.Id == jobId, CancellationToken.None);
            if (job.Status is BackgroundJobStatus.Done or BackgroundJobStatus.Failed)
            {
                return job;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Операция {jobId} не завершилась вовремя.");
    }

    private sealed class StubJobHandler : IJobHandler
    {
        public string Type => "stub";

        public string RequiredPermissionKey => ConsolePermissions.JobsRetry;

        public bool WasInvoked { get; private set; }

        public string? ThrowMessage { get; set; }

        public async Task<string?> RunAsync(
            BackgroundJobRunContext context, Func<int, CancellationToken, Task> reportProgressAsync,
            CancellationToken cancellationToken)
        {
            WasInvoked = true;
            await reportProgressAsync(50, cancellationToken);

            if (ThrowMessage is not null)
            {
                throw new InvalidOperationException(ThrowMessage);
            }

            await reportProgressAsync(100, cancellationToken);
            return "stub-result.txt";
        }
    }
}
