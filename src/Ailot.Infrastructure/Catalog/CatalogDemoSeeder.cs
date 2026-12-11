using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the catalog with the owner's own projects as demo solutions once, before a real seller
/// has filled anything. Idempotent: any product already present stops it.
/// </summary>
public static class CatalogDemoSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var seller = new Seller(
            Slug.Create("glazov-ai"),
            "Glazov AI",
            "ИИ-решения для бизнеса: от задачи до подтверждённого результата.",
            "Оплата по подтверждённому результату, эскроу.",
            "Внедрение на объекте заказчика.");
        db.Sellers.Add(seller);

        var automation = new Category(Slug.Create("avtomatizatsiya"), "Автоматизация", 1);
        var analytics = new Category(Slug.Create("analitika"), "Аналитика", 2);
        var development = new Category(Slug.Create("razrabotka"), "Разработка", 3);
        db.Categories.AddRange(automation, analytics, development);

        db.Products.AddRange(
            new Product(Slug.Create("glazov-estimator"), seller, automation, "GLAZOV.ESTIMATOR", "EST-001",
                "Сметы и расчёт стоимости работ", "<p>Считает сметы и стоимость работ по параметрам заказа.</p>", 4_900_000, 10),
            new Product(Slug.Create("glazov-kit"), seller, development, "GLAZOV.KIT", "KIT-002",
                "Набор инструментов разработчика", "<p>Комплект инструментов для сборки и проверки решений.</p>", 12_000_000, 5),
            new Product(Slug.Create("glazov-ilira"), seller, automation, "GLAZOV.ILIRA", "ILR-003",
                "Обучение и практика с ИИ", "<p>Обучающая платформа с практикой на реальных задачах.</p>", 7_900_000, 8),
            new Product(Slug.Create("glazov-battlemap"), seller, analytics, "GLAZOV.BATTLEMAP", "BTL-004",
                "Карта и разбор ситуаций", "<p>Визуализация и разбор сложных ситуаций для решений.</p>", 15_000_000, 4),
            new Product(Slug.Create("glazov-optima"), seller, analytics, "GLAZOV.OPTIMA", "OPT-005",
                "Оптимизация процессов", "<p>Анализ и оптимизация бизнес-процессов.</p>", 9_500_000, 6),
            new Product(Slug.Create("glazov-merilo"), seller, analytics, "GLAZOV.MERILO", "MRL-006",
                "Измерения и контроль", "<p>Измерение и контроль показателей качества.</p>", 6_000_000, 7),
            new Product(Slug.Create("glazov-tech"), seller, development, "GLAZOV.TECH", "TCH-007",
                "Технологическая платформа", "<p>Платформа для быстрого запуска цифровых продуктов.</p>", 20_000_000, 3),
            new Product(Slug.Create("glazov-eos"), seller, automation, "GLAZOV.EOS", "EOS-008",
                "Экосистема решений", "<p>Связка сервисов в единую экосистему для бизнеса.</p>", 11_000_000, 5));

        await db.SaveChangesAsync(cancellationToken);
    }
}
