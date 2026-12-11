using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class SettingsStoreTests : InfrastructureTestBase
{
    private static string ConnectionString => TestDbContextFactory.ConnectionString;

    [Fact]
    public async Task GetAsync_UnknownKey_ReturnsNull()
    {
        await using var db = TestDbContextFactory.Create();
        var store = new SettingsStore(db, new SettingsConfigurationProvider(ConnectionString));

        Assert.Null(await store.GetAsync("Test:Store:" + Guid.NewGuid().ToString("N"), CancellationToken.None));
    }

    [Fact]
    public async Task SetAsync_ThenGetAsync_RoundTripsTheValue()
    {
        var key = "Test:Store:" + Guid.NewGuid().ToString("N");
        await using var db = TestDbContextFactory.Create();
        var store = new SettingsStore(db, new SettingsConfigurationProvider(ConnectionString));

        await store.SetAsync(key, "первое значение", "user-1", CancellationToken.None);
        Assert.Equal("первое значение", await store.GetAsync(key, CancellationToken.None));

        // Второй SetAsync того же ключа обновляет строку, не создаёт вторую.
        await store.SetAsync(key, "второе значение", "user-2", CancellationToken.None);
        Assert.Equal("второе значение", await store.GetAsync(key, CancellationToken.None));
    }

    [Fact]
    public async Task SetAsync_ReloadsTheConfigurationProvider_SoTheNewValueIsVisibleImmediately()
    {
        var key = "Test:Store:" + Guid.NewGuid().ToString("N");
        var provider = new SettingsConfigurationProvider(ConnectionString);
        provider.Load();
        Assert.False(provider.TryGet(key, out _));

        await using var db = TestDbContextFactory.Create();
        var store = new SettingsStore(db, provider);
        await store.SetAsync(key, "перечитано без перезапуска", null, CancellationToken.None);

        Assert.True(provider.TryGet(key, out var value));
        Assert.Equal("перечитано без перезапуска", value);
    }
}
