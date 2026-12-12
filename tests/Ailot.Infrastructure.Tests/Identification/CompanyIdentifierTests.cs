using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Ai;
using Ailot.Infrastructure.Identification;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Identification;

public class CompanyIdentifierTests
{
    private const string SiteUrl = "https://romashka.ru";
    private const string PageUrl = "https://romashka.ru/about";

    private static CompanyIdentifier Create(
        IWebSearch search,
        IPageCollector pages,
        IAiChatClient ai,
        IdentificationOptions? options = null,
        AiOptions? aiOptions = null)
    {
        options ??= new IdentificationOptions
        {
            IdentificationTimeoutSeconds = 5,
            IdentificationMaxPages = 3,
            IdentificationMaxSearchResults = 5,
        };
        aiOptions ??= new AiOptions { MaxInputChars = 4000 };

        return new CompanyIdentifier(
            search,
            pages,
            ai,
            Options.Create(options),
            Options.Create(aiOptions),
            NullLogger<CompanyIdentifier>.Instance);
    }

    private static string CandidatesJson(params string[] candidates) =>
        $$"""{"candidates":[{{string.Join(",", candidates)}}]}""";

    private static string Candidate(
        string displayName,
        string? siteUrl = null,
        string? inn = null,
        string? city = null,
        string? address = null,
        string? sourceUrl = null,
        int confidence = 80)
    {
        static string Nullable(string? value) =>
            value is null ? "null" : System.Text.Json.JsonSerializer.Serialize(value);

        return $$"""
            {"displayName":{{Nullable(displayName)}},"siteUrl":{{Nullable(siteUrl)}},"inn":{{Nullable(inn)}},
             "ogrn":null,"city":{{Nullable(city)}},"address":{{Nullable(address)}},"activity":null,
             "sourceUrls":[{{Nullable(sourceUrl)}}],"confidence":{{confidence}}}
            """;
    }

    [Fact]
    public async Task IdentifyAsync_Site_ReturnsSingleCandidateFromPage()
    {
        var search = new FakeSearch(false);
        var pages = new FakePageCollector(new Dictionary<string, CollectedPage>
        {
            ["https://romashka.ru/"] = new(PageUrl, "Ромашка — магазин", "текст"),
        });
        var ai = new FakeAi(false);
        var identifier = Create(search, pages, ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput(SiteUrl, CompanyInputKind.Site), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Null(outcome.ErrorMessage);
        Assert.Equal("Ромашка — магазин", candidate.DisplayName);
        Assert.Equal("https://romashka.ru/", candidate.SiteUrl);
        Assert.Contains(PageUrl, candidate.SourceUrls);
        Assert.Equal(90, candidate.Confidence);
        Assert.Empty(search.Queries);
        Assert.Empty(ai.Prompts);
    }

    [Fact]
    public async Task IdentifyAsync_SiteWithoutScheme_IsNormalizedAndRead()
    {
        var pages = new FakePageCollector(new Dictionary<string, CollectedPage>
        {
            ["https://romashka.ru/"] = new(PageUrl, "Ромашка", "текст"),
        });
        var identifier = Create(new FakeSearch(false), pages, new FakeAi(false));

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("romashka.ru", CompanyInputKind.Site), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Equal("https://romashka.ru/", candidate.SiteUrl);
    }

    [Fact]
    public async Task IdentifyAsync_SiteUnreadable_StillReturnsAddressCandidate()
    {
        var identifier = Create(new FakeSearch(false), new FakePageCollector(new Dictionary<string, CollectedPage>()), new FakeAi(false));

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput(SiteUrl, CompanyInputKind.Site), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Equal("romashka.ru", candidate.DisplayName);
        Assert.Equal("https://romashka.ru/", candidate.SiteUrl);
        Assert.Equal(50, candidate.Confidence);
    }

    [Fact]
    public async Task IdentifyAsync_Name_ReturnsCandidatesAndDropsForeignSources()
    {
        var search = new FakeSearch(
            true,
            new WebSearchResult(SiteUrl, "Ромашка", "магазин"),
            new WebSearchResult(PageUrl, "О компании", "контакты"));
        var pages = new FakePageCollector(new Dictionary<string, CollectedPage>
        {
            [PageUrl] = new(PageUrl, "О компании", "ООО «Ромашка», ИНН 2312000000"),
        });
        var ai = new FakeAi(true, CandidatesJson(Candidate(
            "ООО «Ромашка»",
            siteUrl: SiteUrl,
            inn: "2312000000",
            city: "Краснодар",
            address: "ул. Красная, 1",
            sourceUrl: SiteUrl)));
        var identifier = Create(search, pages, ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Null(outcome.ErrorMessage);
        Assert.Equal("ООО «Ромашка»", candidate.DisplayName);
        Assert.Equal("2312000000", candidate.Inn);
        Assert.Equal("Краснодар", candidate.City);
        Assert.Equal("ул. Красная, 1", candidate.Address);
        Assert.Equal(new[] { SiteUrl }, candidate.SourceUrls);
        Assert.Equal(2, search.Queries.Count);
        Assert.Contains("Ромашка ИНН отзывы", search.Queries);
        Assert.Contains("--- search result", ai.Prompts[0]);
        Assert.Contains("Ромашка", ai.Prompts[0]);
    }

    [Fact]
    public async Task IdentifyAsync_ForeignSourceLinks_AreDropped()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var pages = new FakePageCollector(new Dictionary<string, CollectedPage>());
        var ai = new FakeAi(true, CandidatesJson(Candidate(
            "ООО «Ромашка»", sourceUrl: "https://invented.example/")));
        var identifier = Create(search, pages, ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Empty(candidate.SourceUrls);
    }

    [Fact]
    public async Task IdentifyAsync_TaxpayerNumberFromSources_FillsEmptyCandidateInn()
    {
        var search = new FakeSearch(true, new WebSearchResult(PageUrl, "Ромашка", "контакты"));
        var pages = new FakePageCollector(new Dictionary<string, CollectedPage>
        {
            [PageUrl] = new(PageUrl, "Контакты", "ИНН 2312000000, Краснодар"),
        });
        var ai = new FakeAi(true, CandidatesJson(Candidate("ООО «Ромашка»", city: "Краснодар")));
        var identifier = Create(search, pages, ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("2312000000", CompanyInputKind.Inn), CancellationToken.None);

        var candidate = Assert.Single(outcome.Candidates);
        Assert.Equal("2312000000", candidate.Inn);
        Assert.Contains("Taxpayer numbers found", ai.Prompts[0]);
    }

    [Fact]
    public async Task IdentifyAsync_InvalidAnswer_IsRetriedOnce()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var ai = new FakeAi(true, "это не JSON", CandidatesJson(Candidate("ООО «Ромашка»")));
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Single(outcome.Candidates);
        Assert.Equal(2, ai.Prompts.Count);
    }

    [Fact]
    public async Task IdentifyAsync_InvalidAnswerTwice_ReportsUnreadable()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var ai = new FakeAi(true, "не JSON", "и это не JSON");
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("разобрать", outcome.ErrorMessage);
    }

    [Fact]
    public async Task IdentifyAsync_NoSearchResults_ReportsNotFoundWithoutModel()
    {
        var search = new FakeSearch(true);
        var ai = new FakeAi(true, CandidatesJson());
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Неизвестная компания", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("Не нашли", outcome.ErrorMessage);
        Assert.Empty(ai.Prompts);
    }

    [Fact]
    public async Task IdentifyAsync_SearchNotConfigured_ReportsHonestMessage()
    {
        var search = new FakeSearch(false);
        var ai = new FakeAi(true, CandidatesJson());
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("Поиск в интернете не настроен", outcome.ErrorMessage);
        Assert.Empty(search.Queries);
        Assert.Empty(ai.Prompts);
    }

    [Fact]
    public async Task IdentifyAsync_AiNotConfigured_ReportsHonestMessage()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var ai = new FakeAi(false);
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("ИИ не настроен", outcome.ErrorMessage);
    }

    [Fact]
    public async Task IdentifyAsync_AiFails_ReportsFriendlyMessage()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var ai = new FailingAi();
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("Не удалось получить ответ ИИ", outcome.ErrorMessage);
    }

    [Fact]
    public async Task IdentifyAsync_TimeBudgetExceeded_ReportsTimeout()
    {
        var search = new FakeSearch(true, new WebSearchResult(PageUrl, "Ромашка", "магазин"));
        var options = new IdentificationOptions
        {
            IdentificationTimeoutSeconds = 1,
            IdentificationMaxPages = 3,
            IdentificationMaxSearchResults = 5,
        };
        var identifier = Create(search, new SlowPageCollector(), new FakeAi(true, CandidatesJson()), options);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Empty(outcome.Candidates);
        Assert.Contains("слишком много времени", outcome.ErrorMessage);
    }

    [Fact]
    public async Task IdentifyAsync_InvalidInnInAnswer_IsNulledInsteadOfInvented()
    {
        var search = new FakeSearch(true, new WebSearchResult(SiteUrl, "Ромашка", "магазин"));
        var ai = new FakeAi(true, CandidatesJson(Candidate("ООО «Ромашка»", inn: "12345")));
        var identifier = Create(search, new FakePageCollector(new Dictionary<string, CollectedPage>()), ai);

        var outcome = await identifier.IdentifyAsync(
            new CompanyInput("Ромашка", CompanyInputKind.Name), CancellationToken.None);

        Assert.Single(outcome.Candidates);
        Assert.Null(outcome.Candidates[0].Inn);
    }

    private sealed class FakeSearch(bool isConfigured, params WebSearchResult[] results) : IWebSearch
    {
        public bool IsConfigured => isConfigured;

        public List<string> Queries { get; } = [];

        public Task<IReadOnlyList<WebSearchResult>> SearchAsync(
            string query, int maxResults, CancellationToken cancellationToken)
        {
            Queries.Add(query);
            return Task.FromResult<IReadOnlyList<WebSearchResult>>(results.Take(maxResults).ToList());
        }
    }

    private sealed class FakePageCollector(Dictionary<string, CollectedPage> pages) : IPageCollector
    {
        public Task<CollectedPage?> FetchAsync(Uri url, CancellationToken cancellationToken) =>
            Task.FromResult(pages.GetValueOrDefault(url.ToString()));
    }

    private sealed class SlowPageCollector : IPageCollector
    {
        public async Task<CollectedPage?> FetchAsync(Uri url, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
            return null;
        }
    }

    private sealed class FakeAi(bool isConfigured, params string[] answers) : IAiChatClient
    {
        private int _index;

        public bool IsConfigured => isConfigured;

        public List<string> Prompts { get; } = [];

        public Task<string> CompleteAsync(
            string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken)
        {
            Prompts.Add(userPrompt);
            var answer = answers.Length == 0 ? string.Empty : answers[Math.Min(_index, answers.Length - 1)];
            _index++;
            return Task.FromResult(answer);
        }
    }

    private sealed class FailingAi : IAiChatClient
    {
        public bool IsConfigured => true;

        public Task<string> CompleteAsync(
            string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Шлюз ИИ недоступен.");
    }
}
