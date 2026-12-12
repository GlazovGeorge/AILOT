using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Fills the registry attributes of the demo solution cards: industry, stack, maturity and limitations.
/// Idempotent: products that already have an industry are skipped.
/// </summary>
public static class ProductRegistrySeeder
{
    private static readonly string[] Maturities = ["Пилот", "Продукт", "Тираж"];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        var products = await db.Products
            .Where(product => product.Industry == string.Empty)
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);
        if (products.Count == 0)
        {
            return;
        }

        var sellers = await db.Sellers.ToDictionaryAsync(seller => seller.Id, seller => seller.Name, cancellationToken);
        for (var index = 0; index < products.Count; index++)
        {
            var product = products[index];
            var sellerName = sellers.GetValueOrDefault(product.SellerId, string.Empty);
            var (industry, stack) = sellerName switch
            {
                var name when name.Contains("Glazov", StringComparison.OrdinalIgnoreCase) => ("Производство и логистика", "LLM, RAG, API"),
                var name when name.Contains("NeuroFlow", StringComparison.OrdinalIgnoreCase) => ("Финансы и банки", "ML-модели, API, 1С"),
                var name when name.Contains("DataCraft", StringComparison.OrdinalIgnoreCase) => ("Ритейл и e-commerce", "LLM, витрина, интеграции"),
                var name when name.Contains("TalentLab", StringComparison.OrdinalIgnoreCase) => ("HR и обучение", "LLM, RAG, чат-боты"),
                _ => ("Универсальные задачи", "API"),
            };
            product.SetRegistryAttributes(
                industry,
                stack,
                Maturities[index % Maturities.Length],
                "Нужна выгрузка данных заказчика; не заменяет юридическую проверку и решение о закупке.");
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
