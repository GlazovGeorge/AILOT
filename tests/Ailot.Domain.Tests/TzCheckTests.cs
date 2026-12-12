namespace Ailot.Domain.Tests;

public class TzCheckerTests
{
    [Fact]
    public void Check_EmptyText_FindsMissingSections()
    {
        var report = Ailot.Infrastructure.Catalog.TzChecker.Check(string.Empty);

        Assert.True(report.ErrorCount >= 5);
        Assert.True(report.Score < 50);
    }

    [Fact]
    public void Check_CompleteTask_Passes()
    {
        var tz = """
            # Техническое задание: сократить время ответа

            ## 1. Цель
            Ответ за 30 минут.

            ## 2. Проблемы, которые решаем
            - Долгий ответ

            ## 4. Ожидаемый результат
            KPI: время ответа ≤ 30 минут.

            ## 5. Объём работ и этапы
            - Пилот 21 день.

            ## 7. Критерии приёмки
            KPI подтверждён протоколом замера.
            """;

        var report = Ailot.Infrastructure.Catalog.TzChecker.Check(tz);

        Assert.Equal(0, report.ErrorCount);
        Assert.True(report.Score >= 90);
    }

    [Fact]
    public void Check_VagueWords_FindsWarning()
    {
        var tz = "## 1. Цель\nСделать быстро и удобно.\n## 2. Проблемы\nНет.\n## 4. Ожидаемый результат\nKPI 10.\n## 5. Объём работ\nПилот 14 дней.\n## 7. Критерии приёмки\nKPI подтверждён.";

        var report = Ailot.Infrastructure.Catalog.TzChecker.Check(tz);

        Assert.Contains(report.Findings, finding => finding.Code == "vague");
    }

    [Fact]
    public void Check_NoNumbers_FindsKpiWarning()
    {
        var tz = "## 1. Цель\nРешить задачу клиента.\n## 2. Проблемы\nЕсть.\n## 4. Ожидаемый результат\nСтанет лучше.\n## 5. Объём работ\nПилот 14 дней.\n## 7. Критерии приёмки\nПринято.";

        var report = Ailot.Infrastructure.Catalog.TzChecker.Check(tz);

        Assert.Contains(report.Findings, finding => finding.Code == "no-kpi");
    }
}

public class KpiPickerTests
{
    [Fact]
    public void Suggest_ResponseTask_ProposesResponseTime()
    {
        var suggestions = Ailot.Infrastructure.Catalog.KpiPicker.Suggest(
            "Долгий ответ клиенту, заявки теряются, менеджеры перегружены.");

        Assert.Contains(suggestions, suggestion => suggestion.Metric == "Время ответа клиенту");
    }

    [Fact]
    public void Suggest_QualityTask_ProposesErrorRate()
    {
        var suggestions = Ailot.Infrastructure.Catalog.KpiPicker.Suggest(
            "Много ошибок и брака при проверке качества на линии.");

        Assert.Contains(suggestions, suggestion => suggestion.Metric == "Доля ошибок");
    }

    [Fact]
    public void Suggest_EmptyBrief_ReturnsFallback()
    {
        var suggestions = Ailot.Infrastructure.Catalog.KpiPicker.Suggest(string.Empty);

        Assert.Single(suggestions);
        Assert.Equal("Доля автоматизированных обращений", suggestions[0].Metric);
    }

    [Fact]
    public void Suggest_ManySignals_AtMostFive()
    {
        var suggestions = Ailot.Infrastructure.Catalog.KpiPicker.Suggest(
            "ответ заявка конверсия продажи ошибки брак документы отчёт найм кандидат затраты клиент NPS");

        Assert.True(suggestions.Count <= 5);
        Assert.True(suggestions.Count >= 2);
    }
}
