using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the catalog with demo executors and their solutions once, before real sellers have filled
/// anything. Idempotent: any product already present stops it. Abstract images live in the media root
/// under <c>products/&lt;slug&gt;.webp</c>.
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

        var automation = new Category(Slug.Create("avtomatizatsiya"), "Автоматизация", 1);
        var analytics = new Category(Slug.Create("analitika"), "Аналитика", 2);
        var development = new Category(Slug.Create("razrabotka"), "Разработка", 3);
        db.Categories.AddRange(automation, analytics, development);

        var glazov = Seller("glazov-ai", "Glazov AI", "ИИ-решения для бизнеса: от задачи до подтверждённого результата.");
        glazov.SetProfile("Оптовая торговля, Производство", "Обработка текстов, Интеграции с CRM");
        var neuro = Seller("neuroflow", "NeuroFlow", "Автоматизация продаж и маркетинга на ИИ.");
        neuro.SetProfile("Торговля, Услуги, Маркетинг", "Обработка текстов, Чат-боты, Интеграции");
        var data = Seller("datacraft", "DataCraft", "Аналитика данных и прогнозирование.");
        data.SetProfile("Финансы, Торговля, Производство", "Аналитика данных, Прогнозирование");
        var talent = Seller("talentlab", "TalentLab", "ИИ-инструменты для подбора и развития людей.");
        talent.SetProfile("HR, Образование, Услуги", "Обработка текстов, Оценка кандидатов");
        db.Sellers.AddRange(glazov, neuro, data, talent);

        db.Products.AddRange(
            Create(glazov, automation, "estimator", "ESTIMATOR", "EST-001", "Сметы и расчёт стоимости работ", 4_900_000),
            Create(glazov, automation, "ilira", "ILIRA", "ILR-002", "Обучение и практика с ИИ", 7_900_000),
            Create(glazov, analytics, "optima", "OPTIMA", "OPT-003", "Оптимизация процессов", 9_500_000),
            Create(glazov, analytics, "merilo", "MERILO", "MRL-004", "Измерения и контроль", 6_000_000),
            Create(glazov, automation, "eos", "EOS", "EOS-005", "Экосистема решений", 11_000_000),
            Create(glazov, development, "profotbor", "PROFOTBOR", "PRF-006", "Подбор кадров с ИИ", 8_000_000),
            Create(glazov, development, "assistant", "ASSISTANT", "AST-007", "ИИ-ассистент", 7_000_000),
            Create(glazov, analytics, "chatanalyzer", "CHATANALYZER", "CHA-008", "Анализ переписок", 6_500_000),

            Create(neuro, automation, "leadqualifier", "LeadQualifier", "NFL-101", "Квалификация лидов", 5_900_000),
            Create(neuro, automation, "chatbotpro", "ChatBotPro", "NFL-102", "Чат-бот для сайта и мессенджеров", 4_500_000),
            Create(neuro, automation, "emailpilot", "EmailPilot", "NFL-103", "Персонализация рассылок", 6_200_000),
            Create(neuro, analytics, "pipelineai", "PipelineAI", "NFL-104", "Прогноз сделок в CRM", 7_800_000),
            Create(neuro, automation, "socialpilot", "SocialPilot", "NFL-105", "Публикации в соцсетях", 5_600_000),
            Create(neuro, automation, "voicebot", "VoiceBot", "NFL-106", "Голосовой бот", 6_000_000),

            Create(data, analytics, "insightboard", "InsightBoard", "DCR-201", "Дашборд показателей", 6_700_000),
            Create(data, analytics, "forecastai", "ForecastAI", "DCR-202", "Прогноз спроса", 8_400_000),
            Create(data, development, "docparser", "DocParser", "DCR-203", "Разбор документов", 5_300_000),
            Create(data, analytics, "reportgen", "ReportGen", "DCR-204", "Генерация отчётов", 4_900_000),
            Create(data, analytics, "metricwatch", "MetricWatch", "DCR-205", "Мониторинг метрик", 5_700_000),
            Create(data, analytics, "dataclean", "DataClean", "DCR-206", "Очистка данных", 4_600_000),
            Create(data, analytics, "kpipulse", "KpiPulse", "DCR-207", "Пульс KPI", 5_200_000),

            Create(talent, development, "hireassist", "HireAssist", "TLB-301", "Скрининг кандидатов", 6_100_000),
            Create(talent, analytics, "skillmap", "SkillMap", "TLB-302", "Карта навыков команды", 5_400_000),
            Create(talent, automation, "onboardingai", "OnboardingAI", "TLB-303", "Адаптация сотрудников", 5_800_000),
            Create(talent, automation, "mentorbot", "MentorBot", "TLB-304", "Наставник в чате", 4_700_000),
            Create(talent, development, "interviewai", "InterviewAI", "TLB-305", "Автоматическое интервью", 6_300_000),
            Create(talent, analytics, "teampulse", "TeamPulse", "TLB-306", "Пульс команды", 4_400_000),
            Create(talent, development, "learnpath", "LearnPath", "TLB-307", "Траектория обучения", 5_000_000),
            Create(talent, analytics, "recruitscore", "RecruitScore", "TLB-308", "Оценка кандидатов", 6_600_000),
            Create(talent, automation, "peoplechat", "PeopleChat", "TLB-309", "Чат для сотрудников", 5_100_000));

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Seller Seller(string slug, string name, string description) =>
        new(Slug.Create(slug), name, description, "Оплата по подтверждённому результату, эскроу.", "Внедрение на объекте заказчика.");

    private static Product Create(
        Seller seller, Category category, string slug, string name, string sku,
        string shortDescription, long priceKopecks)
    {
        var product = new Product(
            Slug.Create(slug), seller, category, name, sku, shortDescription,
            $"<p>{shortDescription}. Пилот в песочнице с подтверждением результата.</p>", priceKopecks, stockQuantity: 5);
        product.SetManufacturer(ManufacturerFor(seller));
        product.AddImage(0, $"products/{slug}.webp", 800, 800);
        return product;
    }

    private static string ManufacturerFor(Seller seller) => seller.Name switch
    {
        "Glazov AI" => "Glazov AI Lab",
        "NeuroFlow" => "NeuroFlow Labs",
        "DataCraft" => "DataCraft Research",
        "TalentLab" => "TalentLab Studio",
        _ => seller.Name,
    };
}
