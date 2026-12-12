using System.Globalization;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo learning library: three micro-courses with badges, the demo learner with one badge and
/// the sandbox tasks whose expected answers are computed from the deterministic synthetic datasets.
/// Idempotent: any course stops it.
/// </summary>
public static class LearningSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.LearningCourses.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var sales = new LearningCourse(
            "ai-sales",
            "ИИ в продажах: первый пилот",
            "Как найти задачу клиента, собрать бриф и довести пилот до подтверждённого KPI.",
            3,
            "AI-SALES",
            "Бейдж «ИИ в продажах»",
            "Продажи",
            now.AddDays(-90));
        var data = new LearningCourse(
            "data-pilot",
            "Данные в пилоте: baseline и KPI",
            "Как выбрать метрику, замерить baseline на синтетических данных и не подменить результат.",
            2,
            "DATA-PILOT",
            "Бейдж «Данные пилота»",
            "Аналитика",
            now.AddDays(-60));
        var support = new LearningCourse(
            "ai-support",
            "ИИ-поддержка: первая линия",
            "Сценарии ассистента поддержки, эскалации и контроль качества ответов.",
            2,
            "AI-SUPPORT",
            "Бейдж «ИИ-поддержка»",
            "Поддержка",
            now.AddDays(-30));
        db.LearningCourses.AddRange(sales, data, support);
        await db.SaveChangesAsync(cancellationToken);

        var learner = "Иван Глазов";
        var completed = new CourseEnrollment(data.Id, learner, now.AddDays(-20));
        completed.CompleteLesson(data.LessonsCount, now.AddDays(-18));
        completed.CompleteLesson(data.LessonsCount, now.AddDays(-17));
        var inProgress = new CourseEnrollment(sales.Id, learner, now.AddDays(-5));
        inProgress.CompleteLesson(sales.LessonsCount, now.AddDays(-4));
        db.CourseEnrollments.AddRange(completed, inProgress);
        await db.SaveChangesAsync(cancellationToken);

        var tasks = new List<SandboxTask>();
        var tickets = SyntheticDatasets.Find("support-tickets");
        if (tickets is not null)
        {
            var rows = tickets.Generate(40);
            var phone = rows.Count(row => row[2] == "телефон");
            tasks.Add(new SandboxTask(
                "tickets-phone",
                sales.Code,
                2,
                tickets.Code,
                "Сколько обращений в канале «телефон» в демо-выборке из 40 строк?",
                phone.ToString(CultureInfo.InvariantCulture),
                rows.Count,
                now.AddDays(-40)));
        }

        var leads = SyntheticDatasets.Find("crm-leads");
        if (leads is not null)
        {
            var rows = leads.Generate(40);
            var deals = rows.Count(row => row[5] == "сделка");
            tasks.Add(new SandboxTask(
                "leads-deals",
                sales.Code,
                3,
                leads.Code,
                "Сколько лидов дошли до стадии «сделка» в демо-выборке из 40 строк?",
                deals.ToString(CultureInfo.InvariantCulture),
                rows.Count,
                now.AddDays(-35)));
        }

        var orders = SyntheticDatasets.Find("warehouse-orders");
        if (orders is not null)
        {
            var rows = orders.Generate(40);
            var quantity = rows.Sum(row => int.Parse(row[3], CultureInfo.InvariantCulture));
            tasks.Add(new SandboxTask(
                "orders-quantity",
                data.Code,
                1,
                orders.Code,
                "Чему равна суммарная величина «количество» по всем заказам демо-выборки из 40 строк?",
                quantity.ToString(CultureInfo.InvariantCulture),
                rows.Count,
                now.AddDays(-25)));
        }

        db.SandboxTasks.AddRange(tasks);
        await db.SaveChangesAsync(cancellationToken);
    }
}
