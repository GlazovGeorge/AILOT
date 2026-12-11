using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Market.Infrastructure.Catalog;

/// <summary>Заводит словарь <c>characteristics</c> пустым — владелец наполняет значениями сам.</summary>
public static class DictionarySeeder
{
    private const string CharacteristicsKey = "characteristics";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<MarketDbContext>();
        if (await db.Dictionaries.AnyAsync(d => d.Key == CharacteristicsKey, cancellationToken))
        {
            return;
        }

        db.Dictionaries.Add(new Dictionary(CharacteristicsKey, "Характеристики"));
        await db.SaveChangesAsync(cancellationToken);
    }
}
