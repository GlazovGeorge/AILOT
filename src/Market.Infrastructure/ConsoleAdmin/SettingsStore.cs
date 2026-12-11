using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Настройки в таблице <see cref="Setting"/>. Ключ — тот же путь, что читает конфигурация
/// (например <c>Site:BrandName</c>, <c>Checkout:ConsentText</c>) — так значение, сохранённое
/// здесь, и значение, перекрывающее <c>IOptions</c> через <see cref="SettingsConfigurationProvider"/>,
/// это одна и та же запись, а не два разных хранилища с одинаковыми на вид ключами.
/// </summary>
internal sealed class SettingsStore(MarketDbContext db, SettingsConfigurationProvider configurationProvider)
    : ISettingsStore
{
    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken) =>
        await db.Settings.AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task SetAsync(string key, string value, string? updatedByUserId, CancellationToken cancellationToken)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting is null)
        {
            setting = new Setting { Key = key };
            db.Settings.Add(setting);
        }

        setting.Value = value;
        setting.UpdatedAtUtc = DateTime.UtcNow;
        setting.UpdatedByUserId = updatedByUserId;

        await db.SaveChangesAsync(cancellationToken);

        // Синхронно и сразу: следующий же запрос должен увидеть новое значение (карточка требует
        // «без перезапуска»), а не ждать периодического обновления IOptionsMonitor.
        configurationProvider.Reload();
    }
}
