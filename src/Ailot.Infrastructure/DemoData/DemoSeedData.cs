using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.DemoData;

/// <summary>
/// Fixed demo identities shared by the demo seeders: developers attached to the demo catalog sellers,
/// and buyers with contact details used both by the account seed and by the order/review seed. The
/// values are deliberately constants, not random data: a re-run must find the same rows by natural
/// keys (email, seller slug) and the buyer name must match the escrow client name exactly.
/// </summary>
internal static class DemoSeedData
{
    /// <summary>Demo developer attached to the given demo seller slug.</summary>
    internal sealed record DeveloperSeed(
        string Email, string SellerSlug, string SellerName, string SellerDescription,
        string Industries, string Stack, int AgeDays);

    /// <summary>Demo buyer: identity account plus the customer-directory record it is linked to.</summary>
    internal sealed record BuyerSeed(
        string Email, string Name, string Phone, string? CompanyName, string? CompanyInn, int AgeDays);

    /// <summary>Developers of the demo catalog: four existing sellers plus two sellers created with an account.</summary>
    internal static readonly DeveloperSeed[] Developers =
    [
        new("dev1@ailot.demo", "glazov-ai", "Glazov AI", "ИИ-решения для бизнеса: от задачи до подтверждённого результата.",
            "Оптовая торговля, Производство", "Обработка текстов, Интеграции с CRM", -160),
        new("dev2@ailot.demo", "neuroflow", "NeuroFlow", "Автоматизация продаж и маркетинга на ИИ.",
            "Торговля, Услуги, Маркетинг", "Обработка текстов, Чат-боты, Интеграции", -140),
        new("dev3@ailot.demo", "datacraft", "DataCraft", "Аналитика данных и прогнозирование.",
            "Финансы, Торговля, Производство", "Аналитика данных, Прогнозирование", -120),
        new("dev4@ailot.demo", "talentlab", "TalentLab", "ИИ-инструменты для подбора и развития людей.",
            "HR, Образование, Услуги", "Обработка текстов, Оценка кандидатов", -100),
        new("dev5@ailot.demo", "aurora-data", "Aurora Data",
            "Аналитика клиентского поведения и рекомендательные системы для маркетплейсов.",
            "Ритейл, E-commerce, Маркетинг", "Аналитика данных, Рекомендательные системы", -70),
        new("dev6@ailot.demo", "smartops", "SmartOps",
            "Операционная автоматизация: заявки, документы и поддержка первой линии.",
            "Услуги, Логистика, Производство", "Обработка текстов, Интеграции, Чат-боты", -45),
    ];

    /// <summary>
    /// Demo buyers. The three corporate names are the exact strings used as the escrow client name in
    /// the demo escrows, so the customer cabinet can filter its rows by the current buyer name.
    /// </summary>
    internal static readonly BuyerSeed[] Buyers =
    [
        new("buyer1@ailot.demo", "Соколова Инна", "+7 (900) 100-01-01", null, null, -180),
        new("buyer2@ailot.demo", "ООО «ТехноСклад»", "+7 (900) 100-01-02", "ООО «ТехноСклад»", "7701234567", -170),
        new("buyer3@ailot.demo", "ООО «Северный Ветер»", "+7 (900) 100-01-03", "ООО «Северный Ветер»", "7801456789", -165),
        new("buyer4@ailot.demo", "ООО «Гранит-Строй»", "+7 (900) 100-01-04", "ООО «Гранит-Строй»", "5024678901", -155),
        new("buyer5@ailot.demo", "Ершов Пётр", "+7 (900) 100-01-05", null, null, -130),
        new("buyer6@ailot.demo", "Ковалёва Анна", "+7 (900) 100-01-06", null, null, -95),
        new("buyer7@ailot.demo", "Дёмин Игорь", "+7 (900) 100-01-07", null, null, -60),
        new("buyer8@ailot.demo", "Лаврова Мария", "+7 (900) 100-01-08", null, null, -25),
    ];

    /// <summary>
    /// Finds the customer-directory record of a demo buyer by the normalized email, creating an
    /// unlinked record with a standing consent when the account seed did not run. Callers that have
    /// an Identity account link it themselves; the record is the same one either way.
    /// </summary>
    internal static async Task<Customer> EnsureBuyerCustomerAsync(
        AilotDbContext db, BuyerSeed seed, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var normalizedEmail = ContactNormalizer.NormalizeEmail(seed.Email);
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.NormalizedEmail == normalizedEmail, cancellationToken);

        if (customer is null)
        {
            customer = new Customer(seed.Name, seed.Email, seed.Phone, string.Empty);
            customer.SetConsent(nowUtc.AddDays(seed.AgeDays), "регистрация покупателя (демо)");
            db.Customers.Add(customer);
            await db.SaveChangesAsync(cancellationToken);
            return customer;
        }

        if (customer.ConsentAtUtc is null)
        {
            customer.SetConsent(nowUtc.AddDays(seed.AgeDays), "регистрация покупателя (демо)");
            await db.SaveChangesAsync(cancellationToken);
        }

        return customer;
    }
}
