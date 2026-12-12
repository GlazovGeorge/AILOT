using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo mentorship marketplace and the industry forum: the mentor cards with the prices, the
/// paid consultation, the approved questions with the answers and one question on moderation.
/// Idempotent: any mentor stops it.
/// </summary>
public static class MentorshipForumSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Mentors.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var maria = new Mentor(
            "Мария Соколова",
            "Методолог пилотов",
            "Помогает собрать бриф, выбрать KPI и не подменить результат при приёмке. 12 лет в продуктовой аналитике.",
            "Производство и логистика, Ритейл",
            600_000,
            verified: true,
            now.AddDays(-180));
        var artem = new Mentor(
            "Артём Лебедев",
            "Техлид ИИ-решений",
            "Проверяет архитектуру решения и интеграции: что реально сделать за пилот, а что нет.",
            "Финансы и банки, Производство и логистика",
            800_000,
            verified: true,
            now.AddDays(-150));
        var olga = new Mentor(
            "Ольга Ким",
            "Продуктовый наставник для команд",
            "Помогает молодым командам с ролями, сроками и защитой результата перед заказчиком.",
            "HR и обучение",
            450_000,
            verified: false,
            now.AddDays(-90));
        db.Mentors.AddRange(maria, artem, olga);
        await db.SaveChangesAsync(cancellationToken);

        var booking = new MentorBooking(
            maria.Id,
            "Команда «Первые»",
            now.AddDays(2).Date.AddHours(15),
            maria.RatePerHourKopecks,
            now.AddDays(-1));
        booking.Pay(now.AddHours(-12));
        db.MentorBookings.Add(booking);

        var questionOne = new ForumQuestion(
            "Как выбрать baseline, если у заказчика нет данных?",
            "Заказчик хочет пилот по поддержке, но не ведёт учёт времени ответа. С чего начать, чтобы приёмка была честной?",
            "Поддержка",
            "Иван Глазов",
            now.AddDays(-6));
        questionOne.Approve(now.AddDays(-5));
        var questionTwo = new ForumQuestion(
            "Что проверять в решении перед пилотом на производстве?",
            "Какие признаки готовности решения смотреть, если интеграция с линией обязательна?",
            "Производство и логистика",
            "Анна Смирнова",
            now.AddDays(-4));
        questionTwo.Approve(now.AddDays(-4).AddHours(2));
        var pending = new ForumQuestion(
            "Можно ли начать пилот без ИТ-команды заказчика?",
            "Заказчик небольшой, ИТ-отдела нет. Кто со стороны заказчика нужен для доступа к данным?",
            "Ритейл и e-commerce",
            "Пётр Орлов",
            now.AddHours(-3));
        db.ForumQuestions.AddRange(questionOne, questionTwo, pending);
        await db.SaveChangesAsync(cancellationToken);

        db.ForumAnswers.AddRange(
            new ForumAnswer(
                questionOne.Id,
                "Мария Соколова",
                "Начните с ручного замера за неделю: время ответа по логам почты и чата. Затем зафиксируйте baseline письменно и согласуйте протокол замера до старта пилота.",
                now.AddDays(-5).AddHours(3)),
            new ForumAnswer(
                questionOne.Id,
                "Glazov AI",
                "Дополним: если логов нет, подойдёт выборочный хронометраж по 30 обращениям — главное, чтобы выборка была согласована заранее.",
                now.AddDays(-4)),
            new ForumAnswer(
                questionTwo.Id,
                "Артём Лебедев",
                "Смотрите на доступность исторических данных, требования промышленной безопасности и наличие ответственного за приёмку. Без ответственного пилот не закрыть.",
                now.AddDays(-3)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
