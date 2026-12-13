using Ailot.Application;
using Ailot.Domain;
using Ailot.Web.Pages.Cabinet.Products;

namespace Ailot.Web.Tests.Pages;

/// <summary>
/// The draft state of the problems screen: JSON round-trip for TempData and the survey rows parsing.
/// </summary>
public class ProblemDraftStateTests
{
    [Fact]
    public void SerializeThenDeserialize_KeepsDrafts()
    {
        var drafts = new List<SolutionProblemDraft>
        {
            new("manual-order-entry", "Бот заводит заявки сам.",
                [new ProblemMetric("Время ответа", "4 часа", "5 минут", "лог обращений")]),
            new("no-follow-up", "Дожим по сценарию.", []),
        };

        var restored = ProblemDraftState.Deserialize(ProblemDraftState.Serialize(drafts));

        Assert.Equal(2, restored.Count);
        Assert.Equal("manual-order-entry", restored[0].ProblemKey);
        Assert.Equal("5 минут", Assert.Single(restored[0].Metrics).Target);
        Assert.Empty(restored[1].Metrics);
    }

    [Fact]
    public void Deserialize_EmptyOrNull_ReturnsEmptyList()
    {
        Assert.Empty(ProblemDraftState.Deserialize(null));
        Assert.Empty(ProblemDraftState.Deserialize("   "));
        Assert.Empty(ProblemDraftState.Deserialize("не json"));
    }

    [Fact]
    public void ParseMetrics_SkipsEmptyRowsAndKeepsFilled()
    {
        var metrics = ProblemDraftState.ParseMetrics(
            ["Время ответа", "Потери", "", null],
            ["4 часа", "", null, null],
            ["5 минут", "0 %", "", null],
            ["лог", "CRM", null, null]);

        Assert.Equal(2, metrics.Count);
        Assert.Equal("5 минут", metrics[0].Target);
        Assert.Equal("4 часа", metrics[0].Baseline);
        Assert.Equal("0 %", metrics[1].Target);
        Assert.Null(metrics[1].Baseline);
    }

    [Fact]
    public void ParseMetrics_KeepsPartialRowForValidation()
    {
        var metrics = ProblemDraftState.ParseMetrics(
            ["Показатель без цели"], [null], [""], [null]);

        var metric = Assert.Single(metrics);
        Assert.Equal("Показатель без цели", metric.Indicator);
        Assert.Equal("", metric.Target);
    }
}
