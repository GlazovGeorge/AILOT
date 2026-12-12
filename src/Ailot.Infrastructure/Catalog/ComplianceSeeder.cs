using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the compliance library: the norms of 152-ФЗ and the industry regulators, and the links of the
/// demo solutions to the requirements with a checked status. Idempotent: any requirement stops it.
/// </summary>
public static class ComplianceSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ComplianceRequirements.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var storage = new ComplianceRequirement(
            "152-STORAGE",
            "Хранение персональных данных на территории РФ",
            "152-ФЗ",
            "Данные граждан хранятся в базах на территории России; трансграничная передача — по уведомлению.",
            string.Empty,
            now);
        var consent = new ComplianceRequirement(
            "152-CONSENT",
            "Согласие на обработку персональных данных",
            "152-ФЗ",
            "Согласие получено до обработки, цель указана, отзыв согласия возможен.",
            string.Empty,
            now);
        var leaks = new ComplianceRequirement(
            "152-INCIDENT",
            "Уведомление об утечках",
            "152-ФЗ",
            "Инцидент фиксируется, уведомление регулятору и субъектам направляется в установленный срок.",
            string.Empty,
            now);
        var bankSecret = new ComplianceRequirement(
            "REG-BANK",
            "Банковская тайна",
            "152-ФЗ / 395-1",
            "Доступ к данным операций ограничен, передача третьим лицам регламентирована.",
            "Финансы и банки",
            now);
        var retailRules = new ComplianceRequirement(
            "REG-RETAIL",
            "Дистанционная торговля и возвраты",
            "ЗоЗПП",
            "Условия возврата и информация о товаре раскрыты до заказа.",
            "Ритейл и e-commerce",
            now);
        var industrial = new ComplianceRequirement(
            "REG-INDUSTRY",
            "Промышленная безопасность автоматизации",
            "Ростехнадзор / ГОСТ",
            "Изменения в контуре управления линией согласуются с службой промышленной безопасности.",
            "Производство и логистика",
            now);
        db.ComplianceRequirements.AddRange(storage, consent, leaks, bankSecret, retailRules, industrial);
        await db.SaveChangesAsync(cancellationToken);

        var products = await db.Products
            .Where(product => product.IsActive && product.Industry != string.Empty)
            .OrderBy(product => product.Id)
            .Take(24)
            .ToListAsync(cancellationToken);
        var links = new List<ProductCompliance>();
        for (var index = 0; index < products.Count; index++)
        {
            var product = products[index];
            var general = new ProductCompliance(product.Id, index % 2 == 0 ? storage.Id : consent.Id, now);
            general.SetStatus(index % 3 == 0 ? ComplianceStatus.Compliant : index % 3 == 1 ? ComplianceStatus.Partial : ComplianceStatus.Unknown, now);
            links.Add(general);

            var industryRequirement = product.Industry switch
            {
                "Финансы и банки" => bankSecret,
                "Ритейл и e-commerce" => retailRules,
                "Производство и логистика" => industrial,
                _ => null,
            };
            if (industryRequirement is not null)
            {
                var specific = new ProductCompliance(product.Id, industryRequirement.Id, now);
                specific.SetStatus(index % 4 == 0 ? ComplianceStatus.Partial : ComplianceStatus.Compliant, now);
                links.Add(specific);
            }
        }

        db.ProductCompliances.AddRange(links);
        await db.SaveChangesAsync(cancellationToken);
    }
}
