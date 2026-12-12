namespace Ailot.Domain.Tests;

public class RagSearchTests
{
    private static Ailot.Infrastructure.Catalog.RagSearch.Document Doc(string title, string text, string source = "решение", string url = "/x") =>
        new(title, text, source, url);

    [Fact]
    public void Terms_DropsStopWordsAndPunctuation()
    {
        var terms = Ailot.Infrastructure.Catalog.RagSearch.Terms("Кто может сделать контроль качества?");

        Assert.Contains("контроль", terms);
        Assert.Contains("качества", terms);
        Assert.DoesNotContain("кто", terms);
        Assert.DoesNotContain("может", terms);
    }

    [Fact]
    public void Search_TitleMatchRanksHigher()
    {
        var documents = new[]
        {
            Doc("Контроль качества на линии", "ИИ-модель проверяет брак", "кейс", "/Test/Cases"),
            Doc("Чат-бот поддержки", "Отвечает на вопросы и снижает нагрузку, есть контроль качества ответов"),
        };

        var hits = Ailot.Infrastructure.Catalog.RagSearch.Search("контроль качества", documents);

        Assert.Equal(2, hits.Count);
        Assert.Equal("Контроль качества на линии", hits[0].Document.Title);
    }

    [Fact]
    public void Search_NoMatch_Empty()
    {
        var hits = Ailot.Infrastructure.Catalog.RagSearch.Search("маркетинг", [Doc("Кейс", "Производство")]);

        Assert.Empty(hits);
    }

    [Fact]
    public void Search_EmptyQuery_Empty()
    {
        var hits = Ailot.Infrastructure.Catalog.RagSearch.Search("  ", [Doc("Кейс", "Производство")]);

        Assert.Empty(hits);
    }

    [Fact]
    public void Search_RespectsLimit()
    {
        var documents = Enumerable.Range(0, 10)
            .Select(index => Doc("Кейс " + index, "контроль качества"))
            .ToList();

        var hits = Ailot.Infrastructure.Catalog.RagSearch.Search("контроль качества", documents, limit: 3);

        Assert.Equal(3, hits.Count);
    }
}

public class LprAssistantTests
{
    private static Ailot.Infrastructure.Catalog.LprAssistant.Snapshot Snapshot() => new(
        [
            new("Glazov AI", "Производство и логистика", "LLM, RAG", 2, 8, true, true, "/seller/glazov-ai"),
            new("NeuroFlow", "Финансы и банки", "ML", 1, 5, false, false, "/seller/neuroflow"),
        ],
        [
            new("ИИ-контроль качества", "Брак снижен на 40 %", "3 недели", "Glazov AI", "/Test/Cases"),
        ],
        [
            new("CONTROL VISION", "Glazov AI", 240_000_00, "Производство и логистика", "/product/control-vision"),
            new("RISK SCORE", "NeuroFlow", 180_000_00, "Финансы и банки", "/product/risk-score"),
        ],
        210_000_00);

    [Fact]
    public void SellersQuestion_AnswersWithSellers()
    {
        var answer = Ailot.Infrastructure.Catalog.LprAssistant.AnswerQuestion(
            "Кто может сделать ИИ-контроль качества на производстве?", Snapshot());

        Assert.Equal("sellers", answer.Intent);
        Assert.Contains("Glazov AI", answer.Text);
        Assert.Contains("проверена", answer.Text);
        Assert.NotEmpty(answer.Sources);
    }

    [Fact]
    public void CasesQuestion_AnswersWithCases()
    {
        var answer = Ailot.Infrastructure.Catalog.LprAssistant.AnswerQuestion(
            "Какие подтверждённые кейсы есть?", Snapshot());

        Assert.Equal("cases", answer.Intent);
        Assert.Contains("ИИ-контроль качества", answer.Text);
        Assert.Contains("Брак снижен", answer.Text);
    }

    [Fact]
    public void PriceQuestion_AnswersWithMedian()
    {
        var answer = Ailot.Infrastructure.Catalog.LprAssistant.AnswerQuestion(
            "Сколько стоят решения в каталоге?", Snapshot());

        Assert.Equal("price", answer.Intent);
        Assert.Contains("Медиана", answer.Text);
    }

    [Fact]
    public void ComplianceQuestion_AnswersWithCompliance()
    {
        var answer = Ailot.Infrastructure.Catalog.LprAssistant.AnswerQuestion(
            "Что с требованиями 152-ФЗ и compliance?", Snapshot());

        Assert.Equal("compliance", answer.Intent);
        Assert.Contains("152-ФЗ", answer.Text);
    }

    [Fact]
    public void EmptyQuestion_AsksForTopic()
    {
        var answer = Ailot.Infrastructure.Catalog.LprAssistant.AnswerQuestion(string.Empty, Snapshot());

        Assert.Equal("empty", answer.Intent);
        Assert.Empty(answer.Sources);
    }
}
