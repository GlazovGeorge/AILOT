using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Настройки из таблицы <c>Settings</c> поверх остальной конфигурации — значение из БД
/// перекрывает <c>appsettings</c>/env для того же ключа. Строится и читается **до** DI (значения
/// нужны уже при регистрации служб), поэтому — сырой ADO.NET, не <c>MarketDbContext</c>.
/// Недоступность БД или отсутствие таблицы (миграция ещё не применена) не роняют старт —
/// провайдер молча остаётся пустым, платформа работает на <c>appsettings</c>/env.
/// </summary>
public sealed class SettingsConfigurationProvider(string connectionString) : ConfigurationProvider
{
    public override void Load() => LoadCore();

    /// <summary>
    /// Перечитывает таблицу и уведомляет подписчиков (<c>IOptionsSnapshot</c>/<c>IOptionsMonitor</c>)
    /// об изменении — вызывается после сохранения настройки, чтобы значение подхватилось без
    /// перезапуска процесса.
    /// </summary>
    public void Reload()
    {
        LoadCore();
        OnReload();
    }

    private void LoadCore()
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();
            using var command = new NpgsqlCommand("SELECT \"Key\", \"Value\" FROM \"Settings\"", connection);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                values[reader.GetString(0)] = reader.GetString(1);
            }
        }
        catch (NpgsqlException)
        {
            values.Clear();
        }

        Data = values;
    }
}

/// <summary>Источник конфигурации, оборачивающий уже сконструированный <see cref="SettingsConfigurationProvider"/>.</summary>
public sealed class SettingsConfigurationSource(SettingsConfigurationProvider provider) : IConfigurationSource
{
    public IConfigurationProvider Build(IConfigurationBuilder builder) => provider;
}
