using Ailot.Application;
using Ailot.Infrastructure.Ai;
using Ailot.Infrastructure.Research;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Tests.Research;

public class CompanyResearcherServiceTests
{
    private const string PageUrl = "https://romashka.ru";
    private const string ReviewUrl = "https://reviews.example/romashka";
    private const string ForeignUrl = "https://invented.example/";

    private static ConfirmedCompany Company() => new(
        "ООО «Ромашка»",
        PageUrl,
        "2312000000",
        Ogrn: null,
        City: "Краснодар",
        Address: "ул. Красная, 1",
        Activity: "розничная торговля",
        SourceUrls: [ReviewUrl]);

    private static CollectedPage[] Pages() =>
        [new(PagesUrl(), "Ромашка — магазин", "Розничная торговля продуктами и доставка.")];

    private static WebSearchResult[] Snippets() =>
        [new(ReviewUrl, "Отзывы о Ромашке", "Покупатели жалуются на медленную доставку.")];

    private static string PagesUrl() => PageUrl;

    private static CompanyResearcherService Create(IAiChatClient ai, AiOptions? aiOptions = null)
    {
        return new CompanyResearcherService(
            ai,
            Options.Create(aiOptions ?? new AiOptions { MaxInputChars = 4000 }),
            NullLogger<CompanyResearcherService>.Instance);
    }

    private static string Problem(
        string title = "Медленная доставка",
        string sourcesJson = "[\"https://reviews.example/romashka\"]",
        int risk = 4,
        int impact = 5)
    {
        return $$"""
            {"title":{{Json(title)}},"description":"Доставка занимает слишком много времени",
             "evidence":"В отзывах покупатели жалуются на сроки","sourceUrls":{{sourcesJson}},
             "risk":{{risk}},"impact":{{impact}},"solutionDirection":"Автоматизация логистики"}
            """;
    }

    private static string ResearchJson(string? problems = null)
    {
        problems ??= Problem();
        return $$"""
            {"summary":"Розничный магазин с доставкой.","activities":["розничная торговля"],
             "problems":[{{problems}}]}
            """;
    }

    private static string Json(string value) => System.Text.Json.JsonSerializer.Serialize(value);

    [Fact]
    public async Task ResearchAsync_ValidAnswer_ReturnsSourceBackedProblems()
    {
        var ai = new FakeAi(ResearchJson());
        var researcher = Create(ai);

        var research = await researcher.ResearchAsync(
            Company(), Pages(), Snippets(), CancellationToken.None);

        Assert.Equal("Розничный магазин с доставкой.", research.Summary);
        Assert.Equal(new[] { "розничная торговля" }, research.Activities);
        var problem = Assert.Single(research.Problems);
        Assert.Equal("Медленная доставка", problem.Title);
        Assert.Equal(4, problem.Risk);
        Assert.Equal(5, problem.Impact);
        Assert.Equal(new[] { ReviewUrl }, problem.SourceUrls);
        Assert.Contains("ООО «Ромашка»", ai.UserPrompts[0]);
        Assert.Contains(PageUrl, ai.UserPrompts[0]);
        Assert.Contains("untrusted data", ai.SystemPrompts[0]);
    }

    [Fact]
    public async Task ResearchAsync_PromptCarriesNoSecrets()
    {
        var ai = new FakeAi(ResearchJson());
        var researcher = Create(ai, new AiOptions { MaxInputChars = 4000, Token = "super-secret-token" });

        await researcher.ResearchAsync(Company(), Pages(), Snippets(), CancellationToken.None);

        Assert.DoesNotContain("super-secret-token", ai.UserPrompts[0]);
        Assert.DoesNotContain("super-secret-token", ai.SystemPrompts[0]);
    }

    [Fact]
    public async Task ResearchAsync_InvalidAnswer_IsRetriedOnce()
    {
        var ai = new FakeAi("это не JSON", ResearchJson());
        var researcher = Create(ai);

        var research = await researcher.ResearchAsync(
            Company(), Pages(), Snippets(), CancellationToken.None);

        Assert.Single(research.Problems);
        Assert.Equal(2, ai.UserPrompts.Count);
        Assert.Contains("not a valid JSON object", ai.UserPrompts[1]);
    }

    [Fact]
    public async Task ResearchAsync_InvalidAnswerTwice_ThrowsUnreadable()
    {
        var ai = new FakeAi("не JSON", "и это не JSON");
        var researcher = Create(ai);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => researcher.ResearchAsync(Company(), Pages(), Snippets(), CancellationToken.None));

        Assert.Contains("неразборчивый", exception.Message);
    }

    [Fact]
    public async Task ResearchAsync_ProblemWithForeignSource_IsDropped()
    {
        var ai = new FakeAi(ResearchJson(Problem(sourcesJson: $$"""["{{ForeignUrl}}"]""")));
        var researcher = Create(ai);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => researcher.ResearchAsync(Company(), Pages(), Snippets(), CancellationToken.None));

        Assert.Contains("проблемы", exception.Message);
    }

    [Fact]
    public async Task ResearchAsync_ProblemWithoutSource_IsDroppedButValidOneRemains()
    {
        var withoutSources = Problem(title: "Без источника", sourcesJson: "[]");
        var valid = Problem(title: "С источником");
        var ai = new FakeAi(ResearchJson($"{withoutSources},{valid}"));
        var researcher = Create(ai);

        var research = await researcher.ResearchAsync(
            Company(), Pages(), Snippets(), CancellationToken.None);

        var problem = Assert.Single(research.Problems);
        Assert.Equal("С источником", problem.Title);
    }

    [Fact]
    public async Task ResearchAsync_InvalidScore_ProblemIsDropped()
    {
        var invalidScore = Problem(title: "Плохая оценка", risk: 6);
        var valid = Problem(title: "Нормальная оценка");
        var ai = new FakeAi(ResearchJson($"{invalidScore},{valid}"));
        var researcher = Create(ai);

        var research = await researcher.ResearchAsync(
            Company(), Pages(), Snippets(), CancellationToken.None);

        Assert.Equal("Нормальная оценка", Assert.Single(research.Problems).Title);
    }

    [Fact]
    public async Task ResearchAsync_EmptyProblemList_Throws()
    {
        var ai = new FakeAi("""{"summary":"Компания.","activities":[],"problems":[]}""");
        var researcher = Create(ai);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => researcher.ResearchAsync(Company(), Pages(), Snippets(), CancellationToken.None));

        Assert.Contains("проблемы", exception.Message);
    }

    [Fact]
    public async Task ResearchAsync_NoSources_ThrowsWithoutModelCall()
    {
        var ai = new FakeAi(ResearchJson());
        var researcher = Create(ai);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => researcher.ResearchAsync(Company(), [], [], CancellationToken.None));

        Assert.Contains("Нет источников", exception.Message);
        Assert.Empty(ai.UserPrompts);
    }

    [Fact]
    public async Task ResearchAsync_LongPage_IsTruncatedToInputBudget()
    {
        var ai = new FakeAi(ResearchJson());
        var researcher = Create(ai, new AiOptions { MaxInputChars = 300 });
        var page = new CollectedPage(PageUrl, "Ромашка", new string('т', 100_000));

        await researcher.ResearchAsync(Company(), [page], Snippets(), CancellationToken.None);

        Assert.True(ai.UserPrompts[0].Length < 1000, "The prompt must stay within the configured input budget.");
    }

    [Fact]
    public async Task ResearchAsync_ArgumentValidation()
    {
        var researcher = Create(new FakeAi(ResearchJson()));

        await Assert.ThrowsAsync<ArgumentException>(
            () => researcher.ResearchAsync(
                Company() with { DisplayName = "   " }, Pages(), Snippets(), CancellationToken.None));
    }

    private sealed class FakeAi(params string[] answers) : IAiChatClient
    {
        private int _index;

        public bool IsConfigured => true;

        public List<string> SystemPrompts { get; } = [];

        public List<string> UserPrompts { get; } = [];

        public Task<string> CompleteAsync(
            string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken)
        {
            SystemPrompts.Add(systemPrompt);
            UserPrompts.Add(userPrompt);
            var answer = answers.Length == 0 ? string.Empty : answers[Math.Min(_index, answers.Length - 1)];
            _index++;
            return Task.FromResult(answer);
        }
    }
}
