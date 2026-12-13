using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Adds the remaining marketplace categories on top of the demo set: the catalog mirrors the problem
/// areas of the executor path, so a category always has both solutions and canonical problems.
/// Idempotent by slug: existing categories are never touched.
/// </summary>
public static class AdditionalCategorySeeder
{
    private static readonly (string Slug, string Name)[] Categories =
    [
        ("prodazhi", "Продажи и маркетинг"),
        ("podderzhka-klientov", "Поддержка клиентов"),
        ("finansy-i-uchet", "Финансы и учёт"),
        ("dokumenty", "Документы и согласования"),
        ("personal", "Персонал"),
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();

        var existingSlugs = await db.Categories
            .Select(category => category.Slug.Value)
            .ToListAsync(cancellationToken);

        var order = 4;
        foreach (var (slug, name) in Categories)
        {
            if (existingSlugs.Contains(slug, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            db.Categories.Add(new Category(Slug.Create(slug), name, order++));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
