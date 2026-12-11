using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Jobs;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Jobs;

public class BackgroundJobsServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task EnqueueAsync_ValidData_CreatesQueuedJob()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new BackgroundJobsService(db);

        var id = await service.EnqueueAsync("stub", new { ProductId = 5 }, "author-1", CancellationToken.None);

        var item = await service.GetAsync(id, CancellationToken.None);
        Assert.NotNull(item);
        Assert.Equal(BackgroundJobStatus.Queued, item!.Status);
        Assert.Equal(0, item.Progress);
        Assert.Equal("author-1", item.AuthorUserId);
    }

    [Fact]
    public async Task RetryAsync_FailedJob_ReturnsToQueuedAndClearsError()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new BackgroundJobsService(db);
        var id = await service.EnqueueAsync("stub", new { }, "author-1", CancellationToken.None);

        var job = await db.BackgroundJobs.FindAsync([id], CancellationToken.None);
        job!.Status = BackgroundJobStatus.Failed;
        job.Error = "Сбой источника.";
        job.FinishedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(CancellationToken.None);

        var retried = await service.RetryAsync(id, "author-1", CancellationToken.None);

        Assert.True(retried);
        var after = await service.GetAsync(id, CancellationToken.None);
        Assert.Equal(BackgroundJobStatus.Queued, after!.Status);
        Assert.Null(after.Error);
        Assert.Null(after.FinishedAtUtc);
    }

    [Fact]
    public async Task RetryAsync_QueuedJob_ReturnsFalse()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new BackgroundJobsService(db);
        var id = await service.EnqueueAsync("stub", new { }, "author-1", CancellationToken.None);

        var retried = await service.RetryAsync(id, "author-1", CancellationToken.None);

        Assert.False(retried);
    }

    [Fact]
    public async Task RetryAsync_UnknownId_ReturnsFalse()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new BackgroundJobsService(db);

        Assert.False(await service.RetryAsync(999_999, "author-1", CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_ResolvesAuthorNameFromIdentity()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new ApplicationUser { UserName = "jobs-author@example.test", Email = "jobs-author@example.test" };
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        var service = new BackgroundJobsService(db);
        await service.EnqueueAsync("stub", new { }, user.Id, CancellationToken.None);

        var page = await service.ListAsync(1, CancellationToken.None);

        Assert.Equal("jobs-author@example.test", Assert.Single(page.Items).AuthorName);
    }
}
