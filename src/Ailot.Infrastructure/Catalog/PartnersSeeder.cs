using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo integrators with the solution links and the partner consultants with the referral links,
/// the visits and the deals. Idempotent: any integrator stops it.
/// </summary>
public static class PartnersSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Integrators.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var north = new Integrator(
            "Северный интегратор",
            "Москва и Санкт-Петербург",
            "Производство и логистика",
            "Внедрение на производстве: интеграция с линией, обучение смены, ответственность за приёмку KPI.",
            4.6m,
            verified: true,
            now.AddDays(-200));
        var south = new Integrator(
            "Южный интегратор",
            "Краснодар и Ростов-на-Дону",
            "Ритейл и e-commerce",
            "Внедрение в ритейле: витрина, возвраты, поддержка первой линии после пилота.",
            4.2m,
            verified: true,
            now.AddDays(-160));
        var digital = new Integrator(
            "Цифровой контур",
            "Москва",
            "Финансы и банки",
            "Внедрение в финансах: банковская тайна, согласование с комплаенс, обучение операторов.",
            4.8m,
            verified: false,
            now.AddDays(-120));
        db.Integrators.AddRange(north, south, digital);
        await db.SaveChangesAsync(cancellationToken);

        var products = await db.Products
            .Where(product => product.IsActive && product.Industry != string.Empty)
            .OrderBy(product => product.Id)
            .ToListAsync(cancellationToken);
        var links = new List<IntegratorProduct>();
        foreach (var integrator in new[] { north, south, digital })
        {
            var matching = products
                .Where(product => product.Industry == integrator.Industries)
                .Take(4)
                .ToList();
            links.AddRange(matching.Select(product => new IntegratorProduct(integrator.Id, product.Id, now)));
        }

        db.IntegratorProducts.AddRange(links);
        await db.SaveChangesAsync(cancellationToken);

        var alfa = new PartnerConsultant(
            "Алексей Морозов",
            "Консалтинг «Морозов и партнёры»",
            "Москва",
            "REF-ALFA",
            5,
            now.AddDays(-90));
        var beta = new PartnerConsultant(
            "Ирина Волкова",
            "Бюро цифровых решений",
            "Санкт-Петербург",
            "REF-BETA",
            7,
            now.AddDays(-60));
        db.PartnerConsultants.AddRange(alfa, beta);
        await db.SaveChangesAsync(cancellationToken);

        db.PartnerClicks.AddRange(
            new PartnerClick(alfa.Id, alfa.Code, "/catalog", now.AddDays(-20)),
            new PartnerClick(alfa.Id, alfa.Code, "/product/estimator", now.AddDays(-6)),
            new PartnerClick(beta.Id, beta.Code, "/catalog", now.AddDays(-12)));
        db.PartnerDeals.AddRange(
            new PartnerDeal(alfa.Id, 300_000_00, "Пилот ИИ-ассистента поддержки", now.AddDays(-18)),
            new PartnerDeal(beta.Id, 450_000_00, "Пилот контроля качества на линии", now.AddDays(-10)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
