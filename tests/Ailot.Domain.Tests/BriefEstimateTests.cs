namespace Ailot.Domain.Tests;

public class BriefEstimatorTests
{
    [Fact]
    public void Estimate_SimpleBrief_BaseRange()
    {
        var result = Ailot.Infrastructure.Catalog.BriefEstimator.Estimate("Нужен чат-бот для ответов на частые вопросы.");

        Assert.Equal(1, result.Complexity);
        Assert.Equal(120_000_00, result.MinPriceKopecks);
        Assert.Equal(300_000_00, result.MaxPriceKopecks);
        Assert.Equal(14, result.MinDays);
        Assert.Equal(21, result.MaxDays);
    }

    [Fact]
    public void Estimate_ComplexBrief_RaisesComplexity()
    {
        var simple = Ailot.Infrastructure.Catalog.BriefEstimator.Estimate("Нужен чат-бот.");
        var complex = Ailot.Infrastructure.Catalog.BriefEstimator.Estimate(
            "Нужен ассистент: интеграция с 1С и телефонией, безопасность, персональные данные, отчёты.");

        Assert.True(complex.Complexity > simple.Complexity);
        Assert.True(complex.MinPriceKopecks > simple.MinPriceKopecks);
        Assert.True(complex.MinDays > simple.MinDays);
        Assert.Contains(complex.Assumptions, item => item.Contains("1С", StringComparison.Ordinal));
    }

    [Fact]
    public void Estimate_EmptyBrief_BaseRange()
    {
        var result = Ailot.Infrastructure.Catalog.BriefEstimator.Estimate(string.Empty);

        Assert.Equal(1, result.Complexity);
        Assert.NotEmpty(result.Assumptions);
        Assert.NotEmpty(result.Note);
    }

    [Fact]
    public void Estimate_LongBrief_AddsReserve()
    {
        var brief = string.Join(' ', Enumerable.Repeat("слово", 120));
        var result = Ailot.Infrastructure.Catalog.BriefEstimator.Estimate(brief);

        Assert.True(result.Complexity >= 2);
        Assert.Contains(result.Assumptions, item => item.Contains("объём описания", StringComparison.Ordinal));
    }
}

public class TzGeneratorTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 12, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Generate_BuildsSections()
    {
        var draft = new Ailot.Domain.TaskDraft(
            "Сократить время ответа клиенту",
            "Долгий ответ на заявку\nМенеджеры перегружены",
            "Чат-бот первой линии",
            "Ответ в 3 раза быстрее",
            null,
            NowUtc);

        var text = Ailot.Infrastructure.Catalog.TzGenerator.Generate(draft);

        Assert.Contains("Техническое задание: Сократить время ответа клиенту", text);
        Assert.Contains("## 2. Проблемы, которые решаем", text);
        Assert.Contains("Долгий ответ на заявку", text);
        Assert.Contains("Чат-бот первой линии", text);
        Assert.Contains("## 7. Критерии приёмки", text);
        Assert.Contains("ИИ-модель не подключена", text);
    }

    [Fact]
    public void Generate_EmptyLists_ShowsHints()
    {
        var draft = new Ailot.Domain.TaskDraft("Задача", string.Empty, string.Empty, string.Empty, null, NowUtc);

        var text = Ailot.Infrastructure.Catalog.TzGenerator.Generate(draft);

        Assert.Contains("Проблемы не отмечены", text);
        Assert.Contains("Согласовать KPI", text);
    }

    [Fact]
    public void TaskDraft_SaveTz_StoresText()
    {
        var draft = new Ailot.Domain.TaskDraft("Задача", "Проблема", "Решение", "Эффект", null, NowUtc);

        draft.SaveTz("Текст ТЗ", NowUtc.AddHours(1));

        Assert.Equal("Текст ТЗ", draft.TzText);
        Assert.Equal(NowUtc.AddHours(1), draft.TzUpdatedAtUtc);
    }

    [Fact]
    public void TaskDraft_SaveTz_Empty_Throws()
    {
        var draft = new Ailot.Domain.TaskDraft("Задача", "Проблема", "Решение", "Эффект", null, NowUtc);

        Assert.Throws<ArgumentException>(() => draft.SaveTz(" ", NowUtc));
    }
}
