using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Analysis;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds finished diagnostics of invented companies once: they let the result, draft and matching
/// screens be demonstrated without search or model keys. Idempotent: any analysis stops it.
/// </summary>
public static class DemoDiagnosticsSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        // Idempotent by the demo company itself, not by "any analysis": live runs of other companies
        // must not block the demo data.
        if (await db.CompanyAnalyses.AnyAsync(a => a.InputText == "ООО «Ромашка»", cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var retention = TimeSpan.FromDays(30);

        var romashka = Build(
            "ООО «Ромашка»",
            new ConfirmedCompany(
                "ООО «Ромашка»", "romashka-stroy.ru", "7712345678", "1157746123456", "Москва",
                "ул. Складская, 12, стр. 3", "Оптовая торговля стройматериалами", ["https://romashka-stroy.ru"]),
            new CompanyResearch(
                "ООО «Ромашка» — оптовый поставщик стройматериалов со склада в Москве: цемент, гипсокартон, сухие смеси, крепёж. Клиенты — строительные бригады и небольшие магазины, около 40 сотрудников. Продажи идут через сайт, почту и телефон.",
                ["Оптовая торговля стройматериалами"],
                [
                    new BusinessProblem(
                        "Заявки обрабатываются вручную",
                        "Ответ клиенту занимает до 4 часов: заявки с сайта и почты разбираются менеджерами вручную, в нерабочее время не обрабатываются вовсе.",
                        "На странице «Контакты» обещан ответ «в течение рабочего дня»; чата нет. В отзывах клиенты жалуются на долгое ожидание ответа по наличию.",
                        ["https://romashka-stroy.ru/contacts", "https://yandex.ru/maps/org/romashka"],
                        3, 5, "ИИ-обработка входящих заявок"),
                    new BusinessProblem(
                        "Остатки на сайте расходятся со складом",
                        "Каталог обновляется вручную раз в неделю: клиенты заказывают позиции, которых нет, менеджеры тратят время на отказы и подбор замен.",
                        "В каталоге у 18 позиций стоит «в наличии», при этом дата обновления каталога — восьмидневной давности.",
                        ["https://romashka-stroy.ru/catalog"],
                        2, 3, "Синхронизация остатков"),
                    new BusinessProblem(
                        "Менеджеры тонут в типовых вопросах",
                        "До 60 % обращений — наличие, цена, доставка, документы. Одни и те же ответы набираются вручную десятки раз в день.",
                        "Раздел «Вопросы и ответы» на сайте не заполнен; в вакансии менеджеру указана обработка входящих обращений как основная обязанность.",
                        ["https://romashka-stroy.ru/faq"],
                        2, 4, "ИИ-ответы на типовые вопросы")
                ]),
            now, retention);

        var baltles = Build(
            "ООО «Балтлес»",
            new ConfirmedCompany(
                "ООО «Балтлес»", "baltles.ru", "7801123456", null, "Санкт-Петербург",
                null, "Оптовая торговля лесоматериалами", ["https://baltles.ru"]),
            new CompanyResearch(
                "ООО «Балтлес» — поставщик лесоматериалов и пиломатериалов в Санкт-Петербурге. Работает с застройщиками и столярными мастерскими, продажи идут через сайт и отдел продаж.",
                ["Оптовая торговля лесоматериалами"],
                [
                    new BusinessProblem(
                        "Счета готовятся вручную",
                        "Каждый счёт менеджер собирает вручную из прайса и переписки: на один документ уходит до 20 минут, ошибки в реквизитах возвращаются клиентами.",
                        "На сайте нет личного кабинета для документов; в вакансии бухгалтера указана ручная выписка счетов.",
                        ["https://baltles.ru/contacts"],
                        2, 4, "Автоподготовка документов"),
                    new BusinessProblem(
                        "Отчёты для руководства собираются вручную",
                        "Еженедельный отчёт по продажам собирается в Excel вручную: руководитель получает цифры с задержкой в 3–4 дня.",
                        "В вакансии аналитика указано «сбор отчётности из выгрузок 1С».",
                        ["https://baltles.ru/vacancies"],
                        1, 2, "Автосбор отчётности")
                ]),
            now, retention);

        db.CompanyAnalyses.AddRange(romashka, baltles);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static CompanyAnalysis Build(
        string input, ConfirmedCompany company, CompanyResearch result, DateTime now, TimeSpan retention)
    {
        var candidate = new CompanyCandidate(
            company.DisplayName, company.SiteUrl, company.Inn, company.Ogrn, company.City,
            company.Address, company.Activity, company.SourceUrls, 96);

        var analysis = new CompanyAnalysis(
            input, CompanyInputKind.Name, AnalysisJson.Serialize(new[] { candidate }), now, retention);
        analysis.Confirm(AnalysisJson.Serialize(company), now);
        analysis.Queue(now);
        analysis.Start(now);
        analysis.ReportProgress(100, now);
        analysis.Complete(AnalysisJson.Serialize(result), now);
        return analysis;
    }
}
