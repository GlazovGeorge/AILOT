using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>Seeds the starting specialist's micro-tasks once. Idempotent: any task stops it.</summary>
public static class MicroTaskSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.MicroTasks.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        db.MicroTasks.AddRange(
            new MicroTask(
                "Разметить 300 типовых вопросов клиентов",
                "CSV-файл: 300 вопросов с категориями и эталонными ответами.",
                "Каждый вопрос отнесён ровно к одной категории; эталонный ответ проверен по данным компании; доля спорных случаев ≤ 5 %; формат соответствует шаблону.",
                6_000_00, 3, now),
            new MicroTask(
                "Собрать базу ответов по наличию и доставке",
                "База из 80 пар «вопрос — ответ» по наличию, срокам и зонам доставки.",
                "80 пар без дублей; ответы сверены с прайсом и зонами доставки.",
                8_000_00, 4, now),
            new MicroTask(
                "Проверить качество ответов ИИ на 50 диалогах",
                "Таблица разметки 50 диалогов: корректно, ошибка, требует менеджера.",
                "Размечены все 50 диалогов; каждая ошибка с комментарием; итоговая доля ошибок посчитана по шаблону.",
                5_000_00, 2, now),
            new MicroTask(
                "Описать сценарии эскалации менеджеру",
                "Схема из 12 сценариев, когда ИИ обязан передать диалог человеку.",
                "12 сценариев с триггерами; для каждого пример фразы клиента; согласовано с наставником.",
                4_000_00, 2, now),
            new MicroTask(
                "Нормализовать справочник товаров",
                "Справочник 1200 позиций с едиными названиями, единицами и категориями.",
                "Нет дублей; у всех позиций заполнены единицы измерения; категории соответствуют дереву каталога.",
                7_000_00, 3, now));

        await db.SaveChangesAsync(cancellationToken);
    }
}
