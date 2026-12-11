using Market.Application;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class ConsoleAuditQueriesTests : InfrastructureTestBase
{
    [Fact]
    public async Task ListAsync_FilterByUserName_FindsOnlyMatching()
    {
        var unique = Guid.NewGuid().ToString("N");
        await SeedEntryAsync($"Уникальный Пользователь {unique}", "TestAction", "TestObject", unique, DateTime.UtcNow);

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new NoOpAuditLog());

        var page = await queries.ListAsync(
            new ConsoleAuditFilter(unique, null, null, null), 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.ObjectId == unique);
    }

    /// <summary>
    /// Без ICU-коллации на <c>AuditEntries.UserName</c> поиск по журналу не находит запись по
    /// имени пользователя в другом регистре кириллицы под локалью кластера <c>C</c> — колонка
    /// задета той же миграцией, что и поиск по товару/клиенту, но своего регресса до этого теста
    /// не имела.
    /// </summary>
    [Fact]
    public async Task ListAsync_FilterByUserNameDifferentCyrillicCase_FindsMatching()
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        await SeedEntryAsync($"Юрка-{unique} Тестов", "TestAction", "TestObject", unique, DateTime.UtcNow);

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new NoOpAuditLog());

        var lower = await queries.ListAsync(
            new ConsoleAuditFilter($"юрка-{unique}", null, null, null), 1, 200, CancellationToken.None);
        var upper = await queries.ListAsync(
            new ConsoleAuditFilter($"ЮРКА-{unique}", null, null, null), 1, 200, CancellationToken.None);

        Assert.Contains(lower.Items, i => i.ObjectId == unique);
        Assert.Contains(upper.Items, i => i.ObjectId == unique);
    }

    [Fact]
    public async Task ListAsync_FilterByObjectType_ExcludesOtherTypes()
    {
        var unique = Guid.NewGuid().ToString("N");
        await SeedEntryAsync("Тест", "TestAction", $"TypeA-{unique}", "a-" + unique, DateTime.UtcNow);
        await SeedEntryAsync("Тест", "TestAction", $"TypeB-{unique}", "b-" + unique, DateTime.UtcNow);

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new NoOpAuditLog());

        var page = await queries.ListAsync(
            new ConsoleAuditFilter(null, $"TypeA-{unique}", null, null), 1, 200, CancellationToken.None);

        Assert.Single(page.Items);
        Assert.Equal("a-" + unique, page.Items[0].ObjectId);
    }

    [Fact]
    public async Task ListAsync_FilterByDateRange_ExcludesOutsideRange()
    {
        var unique = Guid.NewGuid().ToString("N");
        var insideDay = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-500));
        var outsideDay = insideDay.AddDays(-10);
        await SeedEntryAsync(
            "Тест", "TestAction", "TestObject", "inside-" + unique,
            insideDay.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));
        await SeedEntryAsync(
            "Тест", "TestAction", "TestObject", "outside-" + unique,
            outsideDay.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new NoOpAuditLog());

        var page = await queries.ListAsync(
            new ConsoleAuditFilter(null, null, insideDay, insideDay), 1, 200, CancellationToken.None);

        Assert.Contains(page.Items, i => i.ObjectId == "inside-" + unique);
        Assert.DoesNotContain(page.Items, i => i.ObjectId == "outside-" + unique);
    }

    [Fact]
    public async Task ClearBeforeAsync_DeletesOnlyOlderEntriesAndLogsItself()
    {
        var unique = Guid.NewGuid().ToString("N");
        var oldDay = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-800));
        var cutoff = oldDay.AddDays(5);
        await SeedEntryAsync(
            "Тест", "TestAction", "TestObject", "old-" + unique,
            oldDay.ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));
        await SeedEntryAsync(
            "Тест", "TestAction", "TestObject", "new-" + unique,
            cutoff.AddDays(10).ToDateTime(new TimeOnly(12, 0), DateTimeKind.Utc));

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new AuditLogService(db));

        var deletedCount = await queries.ClearBeforeAsync(cutoff, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(deletedCount >= 1);

        await using var verify = TestDbContextFactory.Create();
        Assert.False(await verify.AuditEntries.AsNoTracking().AnyAsync(e => e.ObjectId == "old-" + unique, CancellationToken.None));
        Assert.True(await verify.AuditEntries.AsNoTracking().AnyAsync(e => e.ObjectId == "new-" + unique, CancellationToken.None));
        Assert.True(await verify.AuditEntries.AsNoTracking().AnyAsync(e => e.Action == "AuditClear", CancellationToken.None));
    }

    [Fact]
    public async Task ListObjectTypesAsync_IncludesSeededType()
    {
        var unique = "UniqueType-" + Guid.NewGuid().ToString("N");
        await SeedEntryAsync("Тест", "TestAction", unique, "1", DateTime.UtcNow);

        await using var db = TestDbContextFactory.Create();
        var queries = new ConsoleAuditQueries(db, new NoOpAuditLog());

        var types = await queries.ListObjectTypesAsync(CancellationToken.None);

        Assert.Contains(unique, types);
    }

    private static async Task SeedEntryAsync(
        string userName, string action, string objectType, string objectId, DateTime createdAtUtc)
    {
        await using var db = TestDbContextFactory.Create();
        db.AuditEntries.Add(new AuditEntry
        {
            UserId = "user-1",
            UserName = userName,
            Action = action,
            ObjectType = objectType,
            ObjectId = objectId,
            Description = "Тестовая запись",
            CreatedAtUtc = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        });
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
