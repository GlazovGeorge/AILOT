using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Fills the demo solutions of the "Glazov AI" seller with catalog problems, canonical wording and
/// surveyed metrics, so the problem-based matching has something to match. Idempotent: any existing
/// link of the seller stops the seeding — an executor's own input is never overwritten.
/// </summary>
public static class GlazovSolutionProblemsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();

        // The value-object column of the slug is not translatable in a WHERE clause, so the seller is
        // picked in memory; the table is tiny and the seeder runs once per release start.
        var sellers = await db.Sellers.AsNoTracking().ToListAsync(cancellationToken);
        var glazov = sellers.FirstOrDefault(seller => seller.Slug.Value == "glazov-ai");
        if (glazov is null)
        {
            return;
        }

        var products = await db.Products
            .Where(product => product.SellerId == glazov.Id)
            .ToListAsync(cancellationToken);
        if (products.Count == 0 ||
            await db.SolutionProblems.AnyAsync(link => products.Select(item => item.Id).Contains(link.ProductId), cancellationToken))
        {
            return;
        }

        var problems = await db.ProblemTypes.ToListAsync(cancellationToken);
        var byKey = problems.ToDictionary(problem => problem.Key, StringComparer.OrdinalIgnoreCase);
        var links = new List<SolutionProblem>();

        void Link(string slug, string key, string description, params (string Indicator, string Baseline, string Target, string Measurement)[] metrics)
        {
            var product = products.FirstOrDefault(item => item.Slug.Value == slug);
            if (product is null || !byKey.TryGetValue(key, out var problem))
            {
                return;
            }

            links.Add(new SolutionProblem(
                product, problem, description,
                metrics.Select(metric => new ProblemMetric(metric.Indicator, metric.Baseline, metric.Target, metric.Measurement)).ToList()));
        }

        Link("estimator", "manual-documents",
            "ESTIMATOR считает сметы и акты по чертежам и таблицам автоматически, менеджер только проверяет результат.",
            ("Время подготовки сметы", "6 часов", "20 минут", "хронометраж отдела"),
            ("Ошибки в сметах", "8 %", "1 %", "сверка с фактом"));
        Link("estimator", "slow-approval",
            "Смета согласуется по цепочке с уведомлениями, статус виден всем участникам.",
            ("Время согласования", "3 дня", "4 часа", "журнал согласований"));

        Link("ilira", "manual-onboarding",
            "ILIRA проводит новичка по программе с практикой и проверками вместо ручных инструкций.",
            ("Время до продуктивности", "60 дней", "20 дней", "оценка руководителя"),
            ("Текучесть в первые 3 месяца", "30 %", "15 %", "HR-отчёт"));

        Link("optima", "manual-order-entry",
            "OPTIMA разбирает заявки из почты, форм и мессенджеров и заводит их в системе сама.",
            ("Время ответа на заявку", "4 часа", "10 минут", "лог обращений"));
        Link("optima", "slow-approval",
            "Маршруты согласований настраиваются и исполняются автоматически.",
            ("Время согласования", "2 дня", "3 часа", "журнал"));

        Link("merilo", "no-payment-control",
            "MERILO следит за оплатами и дебиторкой и напоминает клиентам по сценарию.",
            ("Просроченная дебиторка", "2 млн руб.", "0,5 млн руб.", "отчёт по дебиторке"));
        Link("merilo", "unmanaged-downtime",
            "Простои оборудования фиксируются и разбираются автоматически.",
            ("Время простоя", "60 часов/мес", "20 часов/мес", "журнал простоев"));

        Link("eos", "lost-documents",
            "EOS хранит документы и версии в одном месте, поиск занимает секунды.",
            ("Время поиска документа", "15 минут", "30 секунд", "хронометраж"));
        Link("eos", "manual-order-entry",
            "Сквозная обработка заявок: от входа до задачи исполнителю.",
            ("Время обработки заявки", "6 часов", "30 минут", "лог"));

        Link("profotbor", "manual-onboarding",
            "PROFOTBOR отбирает и вводит сотрудников по профилю с проверками.",
            ("Время закрытия вакансии", "45 дней", "20 дней", "рекрутмент-отчёт"));
        Link("profotbor", "manual-scheduling",
            "Графики и смены строятся по нагрузке автоматически.",
            ("Конфликты смен", "10 шт./мес", "1 шт./мес", "журнал графиков"));

        Link("assistant", "repetitive-questions",
            "ASSISTANT отвечает на типовые вопросы о цене, наличии и статусе без человека.",
            ("Доля вопросов без человека", "5 %", "60 %", "статистика диалогов"));
        Link("assistant", "slow-support",
            "Первая реакция на обращение — сразу, очередь не копится.",
            ("Время первого ответа", "3 часа", "1 минута", "лог поддержки"));

        Link("chatanalyzer", "no-follow-up",
            "CHATANALYZER находит в переписках лиды без дожима и ставит менеджеру задачу.",
            ("Конверсия лида в сделку", "2 %", "6 %", "CRM"));
        Link("chatanalyzer", "slow-support",
            "Качество ответов поддержки видно по метрикам диалогов.",
            ("Время первого ответа", "2 часа", "5 минут", "отчёт по диалогам"));

        db.SolutionProblems.AddRange(links);
        await db.SaveChangesAsync(cancellationToken);
    }
}
