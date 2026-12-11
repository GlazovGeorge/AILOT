using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the catalog with the owner's projects as demo solutions once, before a real seller has
/// filled anything. Idempotent: any product already present stops it. Abstract images live in the
/// media root under <c>products/&lt;slug&gt;.webp</c>.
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
            Create(seller, automation, "estimator", "ESTIMATOR", "EST-001",
                "Сметы и расчёт стоимости работ", "<p>Считает сметы и стоимость работ по параметрам заказа.</p>", 4_900_000),
            Create(seller, automation, "ilira", "ILIRA", "ILR-002",
                "Обучение и практика с ИИ", "<p>Обучающая платформа с практикой на реальных задачах.</p>", 7_900_000),
            Create(seller, analytics, "optima", "OPTIMA", "OPT-003",
                "Оптимизация процессов", "<p>Анализ и оптимизация бизнес-процессов.</p>", 9_500_000),
            Create(seller, analytics, "merilo", "MERILO", "MRL-004",
                "Измерения и контроль", "<p>Измерение и контроль показателей качества.</p>", 6_000_000),
            Create(seller, automation, "eos", "EOS", "EOS-005",
                "Экосистема решений", "<p>Связка сервисов в единую экосистему для бизнеса.</p>", 11_000_000),
            Create(seller, development, "profotbor", "PROFOTBOR", "PRF-006",
                "Подбор кадров с ИИ", "<p>Подбор и оценка кандидатов по требованиям заказчика.</p>", 8_000_000),
            Create(seller, automation, "repetitor", "REPETITOR", "RPT-007",
                "Репетитор и обучение", "<p>Персональный ИИ-репетитор по предметам и навыкам.</p>", 5_500_000),
            Create(seller, development, "assistant", "ASSISTANT", "AST-008",
                "ИИ-ассистент", "<p>Ассистент для сотрудников: ответы, документы, задачи.</p>", 7_000_000),
            Create(seller, analytics, "chatanalyzer", "CHATANALYZER", "CHA-009",
                "Анализ переписок", "<p>Разбор и оценка переписок для контроля качества.</p>", 6_500_000));

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Product Create(
        Seller seller, Category category, string slug, string name, string sku,
        string shortDescription, string descriptionHtml, long priceKopecks)
    {
        var product = new Product(
            Slug.Create(slug), seller, category, name, sku, shortDescription, descriptionHtml, priceKopecks, stockQuantity: 5);
        product.AddImage(0, $"products/{slug}.webp", 800, 800);
        return product;
    }
}
