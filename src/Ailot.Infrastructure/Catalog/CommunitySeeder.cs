using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo community library: practical guides and the webinar schedule with the participants and
/// their questions. Idempotent: any guide stops it.
/// </summary>
public static class CommunitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.Guides.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var guides = new List<GuideItem>
        {
            new(
                "brief",
                "Бриф, из которого получается пилот",
                "Бриф",
                "Пять вопросов заказчику до оценки бюджета: процесс, данные, метрика, ограничения, владелец.",
                "1. Какой процесс болит и где его граница?\n2. Какие данные есть и где они лежат?\n3. По какой метрике поймём, что стало лучше?\n4. Что нельзя менять и какие есть регуляторные ограничения?\n5. Кто со стороны заказчика принимает результат?\n\nЕсли на первые три вопроса нет ответов, пилот превратится в перебор гипотез. Сначала зафиксируйте KPI и baseline.",
                "бриф, диагностика, KPI",
                now.AddDays(-120)),
            new(
                "kpi",
                "KPI без иллюзий: baseline, целевое и способ замера",
                "KPI",
                "Как выбрать метрику, измерить baseline и не подменить результат: чек-лист приёмки.",
                "1. Метрика должна быть измерима до пилота — baseline фиксируется первым.\n2. Целевое значение согласуется до старта, направление (не ниже/не выше) записывается.\n3. Способ замера — из данных заказчика, а не из отчёта исполнителя.\n4. Приёмка — протокол замера с подписями обеих сторон.\n\nПодмена результата: сравнение с другим периодом или срезом. Baseline защищает от этого.",
                "KPI, данные, приёмка",
                now.AddDays(-100)),
            new(
                "documents",
                "Шаблоны договора и NDA: что обязательно",
                "Документы",
                "Конструктор договора и NDA: стороны, предмет, KPI, эскроу, ответственность, подписи.",
                "Договор собирается из полей сделки: стороны, предмет, срок, KPI, порядок оплаты через эскроу, ответственность и порядок разрешения спора.\n\nNDA нужен, когда заказчик передаёт данные до подписания договора. Версии документа хранятся: акт подписывается на конкретной версии.",
                "договор, NDA, эскроу",
                now.AddDays(-80)),
            new(
                "money",
                "Эскроу и вехи: как деньги защищают сделку",
                "Деньги",
                "Вехи «старт / демо / KPI»: каждая разблокируется отдельно, при провале фонд возвращает деньги.",
                "Оплата идёт на эскроу и делится на вехи. Приёмка вехи — подтверждение результата, а не просто сроки.\n\nЕсли KPI не достигнут: спор решает независимый арбитр, гарантийный фонд возвращает деньги заказчику, исполнитель получает право ответа.",
                "эскроу, вехи, возврат",
                now.AddDays(-60)),
            new(
                "data",
                "Синтетические данные для пилота и обучения",
                "Данные",
                "Какие демо-выборки есть на площадке и как использовать их в песочнице и пилоте.",
                "Синтетика обезличена и детерминирована: обращения, лиды и заказы. Для пилота она показывает механику, но замер KPI идёт на данных заказчика.\n\nВ песочнице задания считаются по фиксированной выборке: ответ можно перепроверить на скачанной CSV.",
                "данные, синтетика, песочница",
                now.AddDays(-40)),
            new(
                "marketing",
                "Как заказчику читать карточку решения",
                "Маркетинг",
                "Что означают подтверждённые кейсы, стек, зрелость, compliance и риск исполнителя.",
                "Смотрите на подтверждённые кейсы и протоколы KPI, а не на обещания.\n\nСтек и отрасль — из паспорта решения. Compliance — отметки требований, не аудит. Риск исполнителя — история провалов, споры и сигналы; причина указана рядом с оценкой.",
                "каталог, кейсы, выбор",
                now.AddDays(-20)),
        };
        db.Guides.AddRange(guides);
        await db.SaveChangesAsync(cancellationToken);

        var pilotDay = new Webinar(
            "Демо-день: пилот за 3 недели",
            "Команда AILOT",
            now.AddDays(3).Date.AddHours(15),
            "онлайн",
            Webinar.DefaultCapacity,
            "https://meet.ailot.demo/pilot-day",
            "Показываем путь от брифа до подтверждённого KPI на демо-данных, отвечаем на вопросы.",
            now.AddDays(-14));
        var kpiWebinar = new Webinar(
            "Вебинар: KPI без иллюзий",
            "Мария Соколова, методолог",
            now.AddDays(10).Date.AddHours(12),
            "онлайн",
            50,
            "https://meet.ailot.demo/kpi",
            "Как замерять baseline и не подменить результат при приёмке пилота.",
            now.AddDays(-10));
        var pastDemo = new Webinar(
            "Демо-день: ИИ в поддержке",
            "Команда AILOT",
            now.AddDays(-7).Date.AddHours(15),
            "демо-день",
            80,
            "https://meet.ailot.demo/support",
            "Разбор подтверждённого кейса ИИ-ассистента поддержки.",
            now.AddDays(-30));
        db.Webinars.AddRange(pilotDay, kpiWebinar, pastDemo);
        await db.SaveChangesAsync(cancellationToken);

        db.WebinarRegistrations.AddRange(
            new WebinarRegistration(pilotDay.Id, "ООО «Ромашка»", "buyer@romashka.demo", "Можно ли начать с одной линии?", now.AddDays(-5)),
            new WebinarRegistration(pilotDay.Id, "Анна Смирнова", "anna@demo.ru", "Сколько длится подготовка данных?", now.AddDays(-2)),
            new WebinarRegistration(kpiWebinar.Id, "ООО «Балтлес»", "buyer@baltles.demo", "Кто подписывает протокол замера?", now.AddDays(-1)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
