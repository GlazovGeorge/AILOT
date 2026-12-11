using Market.Application;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class AuditLogServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task WriteAsync_PersistsRecordWithTimestamp()
    {
        var objectId = Guid.NewGuid().ToString("N");

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new AuditLogService(db);
            await service.WriteAsync(
                new AuditRecord("user-1", "Тест Пользователь", "TestAction", "TestObject", objectId, "Описание действия"),
                CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var entry = await verify.AuditEntries.AsNoTracking().SingleAsync(e => e.ObjectId == objectId, CancellationToken.None);
        Assert.Equal("user-1", entry.UserId);
        Assert.Equal("Тест Пользователь", entry.UserName);
        Assert.Equal("TestAction", entry.Action);
        Assert.Equal("TestObject", entry.ObjectType);
        Assert.Equal("Описание действия", entry.Description);
        Assert.True(entry.CreatedAtUtc > DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task WriteAsync_NullUserId_PersistsAsSystemAction()
    {
        var objectId = Guid.NewGuid().ToString("N");

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new AuditLogService(db);
            await service.WriteAsync(
                new AuditRecord(null, "Система", "SystemAction", "TestObject", objectId, "Автоматическое действие"),
                CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var entry = await verify.AuditEntries.AsNoTracking().SingleAsync(e => e.ObjectId == objectId, CancellationToken.None);
        Assert.Null(entry.UserId);
    }
}
