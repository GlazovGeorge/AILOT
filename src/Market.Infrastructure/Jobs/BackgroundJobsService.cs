using System.Text.Json;
using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Jobs;

/// <inheritdoc cref="IBackgroundJobs"/>
internal sealed class BackgroundJobsService(MarketDbContext db) : IBackgroundJobs
{
    public async Task<int> EnqueueAsync(
        string type, object parameters, string authorUserId, CancellationToken cancellationToken)
    {
        var job = new BackgroundJob
        {
            Type = type,
            Status = BackgroundJobStatus.Queued,
            Parameters = JsonSerializer.Serialize(parameters),
            Progress = 0,
            QueuedAtUtc = DateTime.UtcNow,
            AuthorUserId = authorUserId,
        };

        db.BackgroundJobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);
        return job.Id;
    }

    public async Task<Paged<BackgroundJobItem>> ListAsync(int page, CancellationToken cancellationToken)
    {
        var query = db.BackgroundJobs.AsNoTracking().OrderByDescending(j => j.QueuedAtUtc);
        var paged = await Paging.ToPagedAsync(query, page, cancellationToken);
        return new Paged<BackgroundJobItem>(await ToItemsAsync(paged.Items, cancellationToken), paged.Page, paged.TotalPages);
    }

    public async Task<BackgroundJobItem?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var job = await db.BackgroundJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job is null)
        {
            return null;
        }

        return (await ToItemsAsync([job], cancellationToken))[0];
    }

    public async Task<Paged<BackgroundJobItem>> ListByTypesAsync(
        IReadOnlyCollection<string> types, int page, CancellationToken cancellationToken)
    {
        var query = db.BackgroundJobs.AsNoTracking()
            .Where(j => types.Contains(j.Type))
            .OrderByDescending(j => j.QueuedAtUtc);
        var paged = await Paging.ToPagedAsync(query, page, cancellationToken);
        return new Paged<BackgroundJobItem>(await ToItemsAsync(paged.Items, cancellationToken), paged.Page, paged.TotalPages);
    }

    public async Task<int> GetActiveCountForUserAsync(string authorUserId, CancellationToken cancellationToken) =>
        await db.BackgroundJobs.AsNoTracking().CountAsync(
            j => j.AuthorUserId == authorUserId
                && (j.Status == BackgroundJobStatus.Queued || j.Status == BackgroundJobStatus.Running),
            cancellationToken);

    public async Task<bool> RetryAsync(int id, string actingUserId, CancellationToken cancellationToken)
    {
        var job = await db.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        if (job is null || job.Status != BackgroundJobStatus.Failed)
        {
            return false;
        }

        job.Status = BackgroundJobStatus.Queued;
        job.Progress = 0;
        job.QueuedAtUtc = DateTime.UtcNow;
        job.StartedAtUtc = null;
        job.FinishedAtUtc = null;
        job.Error = null;
        job.ResultFileName = null;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<IReadOnlyList<BackgroundJobItem>> ToItemsAsync(
        IReadOnlyList<BackgroundJob> jobs, CancellationToken cancellationToken)
    {
        var authorIds = jobs.Select(j => j.AuthorUserId).Distinct().ToList();
        var authorNames = authorIds.Count == 0
            ? new Dictionary<string, string>()
            : await db.Users.AsNoTracking()
                .Where(u => authorIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.UserName ?? u.Id, cancellationToken);

        return jobs
            .Select(j => new BackgroundJobItem(
                j.Id, j.Type, j.Status, j.Progress, j.QueuedAtUtc, j.StartedAtUtc, j.FinishedAtUtc,
                j.AuthorUserId, authorNames.GetValueOrDefault(j.AuthorUserId, "Удалённая учётная запись"),
                j.ResultFileName, j.Error))
            .ToList();
    }
}
