using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ailot.Infrastructure.Tests.Problems;

public class ProblemClassifierTests : InfrastructureTestBase
{
    private static async Task<AilotDbContext> SeedAsync()
    {
        var db = TestDbContextFactory.Create();
        var sales = new ProblemArea("Продажи и маркетинг", 10);
        var manualOrders = new ProblemType(
            sales, "manual-order-entry", "Заявки обрабатываются вручную",
            "Менеджеры вручную переносят заявки из почты и форм: ответ занимает часы, часть заявок теряется.",
            ["Время ответа на заявку (минуты)", "Доля потерянных заявок (%)"]);
        db.ProblemAreas.Add(sales);
        db.ProblemTypes.Add(manualOrders);
        await db.SaveChangesAsync();
        return db;
    }

    private static ProblemClassifier Create(AilotDbContext db, IAiChatClient chat) =>
        new(chat, new ProblemCatalogQueries(db), NullLogger<ProblemClassifier>.Instance);

    [Fact]
    public async Task ClassifyAsync_ModelProposesValidKey_UsesItWithModelWording()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(true, """
            {"problemKey":"manual-order-entry","areaName":"Продажи и маркетинг","suggestedDescription":"Заявки заносятся в систему вручную, ответ занимает часы."}
            """);

        var result = await Create(db, chat).ClassifyAsync("Заявки из почты переносим руками", CancellationToken.None);

        Assert.True(result.IsDictionaryMatch);
        Assert.True(result.ModelGenerated);
        Assert.Equal("manual-order-entry", result.ProblemKey);
        Assert.Equal("Продажи и маркетинг", result.AreaName);
        Assert.Equal("Заявки заносятся в систему вручную, ответ занимает часы.", result.SuggestedText);
        Assert.NotNull(result.ProblemTypeId);
    }

    [Fact]
    public async Task ClassifyAsync_ModelUnknownKey_FallsBackToKeywords()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(true, """
            {"problemKey":"invented-problem","areaName":"Выдумка","suggestedDescription":"Не из словаря"}
            """);

        var result = await Create(db, chat).ClassifyAsync("Заявки обрабатываются вручную и теряются", CancellationToken.None);

        Assert.True(result.IsDictionaryMatch);
        Assert.False(result.ModelGenerated);
        Assert.Equal("manual-order-entry", result.ProblemKey);
        Assert.Equal(
            "Менеджеры вручную переносят заявки из почты и форм: ответ занимает часы, часть заявок теряется.",
            result.SuggestedText);
    }

    [Fact]
    public async Task ClassifyAsync_ModelFails_KeywordFallbackKeepsWorking()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(true, () => throw new InvalidOperationException("gateway down"));

        var result = await Create(db, chat).ClassifyAsync("заявки вручную", CancellationToken.None);

        Assert.True(result.IsDictionaryMatch);
        Assert.False(result.ModelGenerated);
        Assert.Equal("manual-order-entry", result.ProblemKey);
    }

    [Fact]
    public async Task ClassifyAsync_GatewayNotConfigured_UsesKeywords()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(false, string.Empty);

        var result = await Create(db, chat).ClassifyAsync("заявки обрабатываются вручную", CancellationToken.None);

        Assert.True(result.IsDictionaryMatch);
        Assert.False(result.ModelGenerated);
        Assert.Equal("manual-order-entry", result.ProblemKey);
    }

    [Fact]
    public async Task ClassifyAsync_NoDictionaryMatch_StaysUnboundAndHonest()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(false, string.Empty);

        var result = await Create(db, chat).ClassifyAsync("производство уникальных деталей на заказ", CancellationToken.None);

        Assert.False(result.IsDictionaryMatch);
        Assert.Null(result.ProblemTypeId);
        Assert.Null(result.ProblemKey);
        Assert.Null(result.AreaName);
        Assert.Equal("производство уникальных деталей на заказ", result.SuggestedText);
    }

    [Fact]
    public async Task ClassifyAsync_EmptyInput_Throws()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(false, string.Empty);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Create(db, chat).ClassifyAsync("   ", CancellationToken.None));
    }

    [Fact]
    public async Task ClassifyAsync_ModelAnswerWithoutObject_FallsBack()
    {
        await using var db = await SeedAsync();
        var chat = new FakeChat(true, "[1,2,3]");

        var result = await Create(db, chat).ClassifyAsync("заявки вручную", CancellationToken.None);

        Assert.True(result.IsDictionaryMatch);
        Assert.False(result.ModelGenerated);
    }

    private sealed class FakeChat : IAiChatClient
    {
        private readonly Func<string> _answer;

        public FakeChat(bool isConfigured, string answer)
            : this(isConfigured, () => answer)
        {
        }

        public FakeChat(bool isConfigured, Func<string> answer)
        {
            IsConfigured = isConfigured;
            _answer = answer;
        }

        public bool IsConfigured { get; }

        public Task<string> CompleteAsync(
            string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken) =>
            Task.FromResult(_answer());
    }
}
