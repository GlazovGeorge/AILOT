using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Npgsql;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class SettingsConfigurationProviderTests
{
    private static string ConnectionString => TestDbContextFactory.ConnectionString;

    [Fact]
    public void Load_ReadsExistingRow_FromSettingsTable()
    {
        var key = "Test:ProviderRead:" + Guid.NewGuid().ToString("N");
        SeedSetting(key, "значение");

        var provider = new SettingsConfigurationProvider(ConnectionString);
        provider.Load();

        Assert.True(provider.TryGet(key, out var value));
        Assert.Equal("значение", value);
    }

    [Fact]
    public void Load_BadConnectionString_DoesNotThrow_AndStaysEmpty()
    {
        // Порт заведомо не слушает — тот же класс отказа, что «БД недоступна».
        var provider = new SettingsConfigurationProvider(
            "Host=127.0.0.1;Port=1;Database=doesnotexist;Username=postgres;Timeout=1");

        var exception = Record.Exception(provider.Load);

        Assert.Null(exception);
        Assert.False(provider.TryGet("Site:BrandName", out _));
    }

    [Fact]
    public void Reload_PicksUpValueWrittenAfterInitialLoad()
    {
        var provider = new SettingsConfigurationProvider(ConnectionString);
        provider.Load();

        var key = "Test:ProviderReload:" + Guid.NewGuid().ToString("N");
        Assert.False(provider.TryGet(key, out _));

        SeedSetting(key, "появилось после Load");
        provider.Reload();

        Assert.True(provider.TryGet(key, out var value));
        Assert.Equal("появилось после Load", value);
    }

    private static void SeedSetting(string key, string value)
    {
        using var connection = new NpgsqlConnection(ConnectionString);
        connection.Open();
        using var command = new NpgsqlCommand(
            "INSERT INTO \"Settings\" (\"Key\", \"Value\", \"UpdatedAtUtc\") VALUES (@key, @value, now())"
            + " ON CONFLICT (\"Key\") DO UPDATE SET \"Value\" = EXCLUDED.\"Value\"",
            connection);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("value", value);
        command.ExecuteNonQuery();
    }
}
