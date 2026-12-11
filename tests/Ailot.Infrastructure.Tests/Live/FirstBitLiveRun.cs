using System.Text;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Ai;
using Ailot.Infrastructure.Identification;
using Ailot.Infrastructure.Research;
using Ailot.Infrastructure.Web;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Live;

/// <summary>Temporary live run: real pages, real local OpenAI-compatible model, real pipeline code.</summary>
public class FirstBitLiveRun
{
    private const string Model =
        "qwen3.8-27b-turbo-fable-cold-fusion-735-882-heretic-uncensored-neo-coder-max-mtp";
    private const string AiBase = "http://127.0.0.1:1234/v1";
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36";

    [Fact]
    public async Task Run()
    {
        var report = new StringBuilder();
        report.AppendLine("# Живой прогон AILOT — «Первый Бит» (1cbit.ru)");
        report.AppendLine();
        report.AppendLine($"Модель: `{Model}` через локальный OpenAI-совместимый сервер `{AiBase}` (LM Studio).");
        report.AppendLine("Источники: живые страницы интернета, собранные настоящим загрузчиком.");

        var aiOptions = new AiOptions
        {
            Address = AiBase,
            Token = "local",
            Model = Model,
            TimeoutSeconds = 900,
            MaxInputChars = 24_000,
            ReasoningEffort = "none",
        };
        var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var pageOptions = new PageCollectorOptions
        {
            UserAgent = BrowserUserAgent,
            TimeoutSeconds = 25,
            MaxPageBytes = 2_000_000,
            MaxRedirects = 5,
        };
        var collector = new HttpPageCollector(
            http,
            Options.Create(pageOptions),
            new RobotsPolicyCache(Options.Create(pageOptions)),
            new DnsHostAddressResolver(),
            NullLogger<HttpPageCollector>.Instance);
        var ai = new OpenAiCompatibleChatClient(
            http, Options.Create(aiOptions), NullLogger<OpenAiCompatibleChatClient>.Instance);
        var search = new SeedSearch();
        var identifier = new CompanyIdentifier(
            search,
            collector,
            ai,
            Options.Create(new IdentificationOptions
            {
                IdentificationTimeoutSeconds = 900,
                IdentificationMaxPages = 4,
                IdentificationMaxSearchResults = 6,
            }),
            Options.Create(aiOptions),
            NullLogger<CompanyIdentifier>.Instance);
        var researcher = new CompanyResearcherService(
            ai, Options.Create(aiOptions), NullLogger<CompanyResearcherService>.Instance);
        var preview = new Ailot.Infrastructure.Preview.TemplatePreview(
            Options.Create(new Ailot.Infrastructure.Preview.PreviewOptions()),
            NullLogger<Ailot.Infrastructure.Preview.TemplatePreview>.Instance);

        report.AppendLine();
        report.AppendLine("## Шаг 1. Идентификация сайта (как нажатие «Начать анализ» по адресу)");
        var siteRun = await identifier.IdentifyAsync(
            CompanyInputParser.Parse("https://www.1cbit.ru"), CancellationToken.None);
        report.AppendLine($"Вид ввода: сайт. Ошибка: {siteRun.ErrorMessage ?? "нет"}.");
        foreach (var candidate in siteRun.Candidates)
        {
            report.AppendLine($"- Кандидат: **{candidate.DisplayName}**, сайт {candidate.SiteUrl}, уверенность {candidate.Confidence}");
        }

        var siteUri = new Uri("https://www.1cbit.ru/");
        report.AppendLine($"- Превью (шаблон): {preview.BuildPreviewUri(siteUri)}");

        report.AppendLine();
        report.AppendLine("## Шаг 2. Идентификация по названию «Первый Бит» (поиск подставлен посевом ссылок)");
        var nameRun = await identifier.IdentifyAsync(
            CompanyInputParser.Parse("Первый Бит"), CancellationToken.None);
        report.AppendLine($"Ошибка: {nameRun.ErrorMessage ?? "нет"}; кандидатов: {nameRun.Candidates.Count}.");
        foreach (var candidate in nameRun.Candidates)
        {
            report.AppendLine(
                $"- **{candidate.DisplayName}** · ИНН {candidate.Inn ?? "—"} · ОГРН {candidate.Ogrn ?? "—"} · " +
                $"{candidate.City ?? "—"} · {candidate.Address ?? "—"} · уверенность {candidate.Confidence}");
        }

        var confirmed = nameRun.Candidates.FirstOrDefault(
            candidate => candidate.Inn == "7728361580")
            ?? nameRun.Candidates.FirstOrDefault()
            ?? new CompanyCandidate(
                "ООО «ПЕРВЫЙ БИТ»", "https://www.1cbit.ru", "7728361580", "1177746107362",
                "Москва", "117437, Москва, ул. Академика Волгина, д. 14, к. 2, кв. 100", null,
                ["https://www.1cont.ru/contragent/1177746107362"], 80);

        report.AppendLine();
        report.AppendLine($"Подтверждённая компания для разбора: **{confirmed.DisplayName}**, ИНН {confirmed.Inn ?? "—"}.");

        report.AppendLine();
        report.AppendLine("## Шаг 3. Сбор открытых страниц для разбора (настоящий загрузчик)");
        var pages = new List<CollectedPage>();
        foreach (var url in SeedSearch.Urls.Take(6))
        {
            var page = await collector.FetchAsync(new Uri(url), CancellationToken.None);
            report.AppendLine($"- {url} → {(page is null ? "не прочитана" : $"прочитана, {page.Text.Length} знаков")}");
            if (page is not null)
            {
                pages.Add(page);
            }
        }

        report.AppendLine();
        report.AppendLine("## Шаг 4. Разбор компании моделью (настоящий вызов, проверка схемой и фильтрами кода)");
        var company = new ConfirmedCompany(
            confirmed.DisplayName, confirmed.SiteUrl, confirmed.Inn, confirmed.Ogrn,
            confirmed.City, confirmed.Address, confirmed.Activity, confirmed.SourceUrls);
        var research = await researcher.ResearchAsync(company, pages, SeedSearch.Results, CancellationToken.None);
        report.AppendLine();
        report.AppendLine($"**Чем занимается:** {research.Summary}");
        report.AppendLine();
        report.AppendLine("**Направления:** " + string.Join(", ", research.Activities));
        report.AppendLine();
        report.AppendLine("| # | Проблема | Риск | Эффект | Источники |");
        report.AppendLine("|---|---|---|---|---|");
        var index = 1;
        foreach (var problem in research.Problems)
        {
            report.AppendLine(
                $"| {index++} | **{problem.Title}** — {problem.Description} Доказательство: {problem.Evidence} " +
                $"Решение: {problem.SolutionDirection} | {problem.Risk} | {problem.Impact} | " +
                string.Join(", ", problem.SourceUrls) + " |");
        }

        File.WriteAllText(
            @"D:\IT\GlazovAI\.tmp\live-run-result.md", report.ToString(), new UTF8Encoding(false));
    }

    private sealed class SeedSearch : IWebSearch
    {
        public static readonly string[] Urls =
        [
            "https://www.1cont.ru/contragent/1177746107362",
            "https://www.klerk.ru/company/244/rating/",
            "https://v8.1c.ru/partner/53148/",
            "https://www.klerk.ru/company/244/reviews/",
            "https://consulting.1c.ru/partners/106623.html",
            "https://1c.ru/solutions/public/details/1367131",
        ];

        public static readonly WebSearchResult[] Results =
        [
            new("https://www.1cont.ru/contragent/1177746107362",
                "ООО «ПЕРВЫЙ БИТ»: ИНН 7728361580, реквизиты",
                "ОГРН 1177746107362, Москва, ул. Академика Волгина, 14к2, ОКВЭД 82.99"),
            new("https://www.klerk.ru/company/244/rating/",
                "Первый Бит — рейтинг и отзывы о компании",
                "Клерк.Рейтинг 24 из 100, 1,9 из 5 при 7 отзывах, 10 место в категории Обслуживание 1С"),
            new("https://v8.1c.ru/partner/53148/",
                "1С:Первый Бит, Балашиха — официальный партнёр 1С",
                "255 внедрений, 22 отзыва, 104 клиента на сопровождении"),
            new("https://www.klerk.ru/company/244/reviews/",
                "Отзывы о компании Первый Бит",
                "Отзывы клиентов о компании Первый Бит"),
            new("https://consulting.1c.ru/partners/106623.html",
                "1С:Первый Бит, Москва — Центр бюджетного учёта",
                "Партнёр 1С в Москве, бюджетный учёт"),
            new("https://1c.ru/solutions/public/details/1367131",
                "Справочник «Внедрённые решения»",
                "Внедрения на платформе 1С:Предприятие"),
        ];

        public bool IsConfigured => true;

        public Task<IReadOnlyList<WebSearchResult>> SearchAsync(
            string query, int maxResults, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<WebSearchResult>>(Results.Take(maxResults).ToList());
    }
}
