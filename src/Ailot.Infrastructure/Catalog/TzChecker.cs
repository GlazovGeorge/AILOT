namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Check of the technical task for completeness and vague wording. The AI model is not connected in the
/// prototype, so the check is a transparent checklist: the required sections, the measurable KPI, the
/// term and the words that hide the criteria behind "fast and convenient".
/// </summary>
public static class TzChecker
{
    /// <summary>One finding of the check.</summary>
    /// <param name="Code">Machine code of the finding.</param>
    /// <param name="Title">What is missing or vague.</param>
    /// <param name="Advice">What to add or fix.</param>
    /// <param name="Severity">error, warning or info.</param>
    public sealed record Finding(string Code, string Title, string Advice, string Severity);

    /// <summary>Result of the check with the score from 0 to 100.</summary>
    public sealed record Report(int Score, IReadOnlyList<Finding> Findings)
    {
        /// <summary>Number of the errors.</summary>
        public int ErrorCount => Findings.Count(finding => finding.Severity == "error");

        /// <summary>Number of the warnings.</summary>
        public int WarningCount => Findings.Count(finding => finding.Severity == "warning");
    }

    private static readonly string[] VagueWords = ["быстро", "удобно", "качественно", "эффективно", "оптимально", "современно"];

    private static readonly (string Code, string Header, string Title, string Advice)[] RequiredSections =
    [
        ("goal", "## 1. Цель", "Нет раздела цели", "Добавьте цель: какую задачу заказчика решает пилот."),
        ("problems", "## 2. Проблемы", "Нет раздела проблем", "Перечислите проблемы, которые подтверждал заказчик."),
        ("result", "## 4. Ожидаемый результат", "Нет ожидаемого результата", "Опишите результат и метрику, по которой его примут."),
        ("stages", "## 5. Объём работ", "Нет объёма работ и этапов", "Добавьте этапы: данные, настройка, пилот, замер KPI."),
        ("acceptance", "## 7. Критерии приёмки", "Нет критериев приёмки", "Добавьте критерии: KPI подтверждён протоколом замера."),
    ];

    /// <summary>Checks the technical task text and returns the findings with the score.</summary>
    public static Report Check(string tzText)
    {
        var text = (tzText ?? string.Empty).Trim();
        var lower = text.ToLowerInvariant();
        var findings = new List<Finding>();
        if (text.Length < 200)
        {
            findings.Add(new Finding(
                "short",
                "ТЗ короче 200 знаков",
                "Короткое ТЗ не фиксирует объём и критерии — дополните разделы.",
                "warning"));
        }

        foreach (var section in RequiredSections)
        {
            if (!text.Contains(section.Header, StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new Finding(section.Code, section.Title, section.Advice, "error"));
            }
        }

        if (lower.Contains("не отмечены", StringComparison.Ordinal))
        {
            findings.Add(new Finding(
                "empty-brief",
                "Проблемы или направления не отмечены в брифе",
                "Заполните проблемы и направления до генерации ТЗ.",
                "warning"));
        }

        var vague = VagueWords.Where(word => lower.Contains(word, StringComparison.Ordinal)).Distinct().ToList();
        if (vague.Count > 0)
        {
            findings.Add(new Finding(
                "vague",
                $"Неточные формулировки: {string.Join(", ", vague)}",
                "Замените слова на измеримые критерии: значение, единица, способ замера.",
                "warning"));
        }

        var resultSection = SectionText(text, "## 4. Ожидаемый результат");
        if (!lower.Contains("kpi", StringComparison.Ordinal) && !ContainsDigits(resultSection))
        {
            findings.Add(new Finding(
                "no-kpi",
                "KPI без цифр",
                "Укажите метрику и целевое значение: например, время ответа ≤ 30 минут.",
                "warning"));
        }

        if (!lower.Contains("срок", StringComparison.Ordinal) && !lower.Contains("дней", StringComparison.Ordinal))
        {
            findings.Add(new Finding(
                "no-term",
                "Не указан срок",
                "Добавьте срок пилота или дедлайн приёмки.",
                "warning"));
        }

        if (lower.Contains("интеграц", StringComparison.Ordinal) && lower.Contains("без изменений", StringComparison.Ordinal))
        {
            findings.Add(new Finding(
                "contradiction",
                "Возможное противоречие: интеграция и «без изменений»",
                "Уточните, какие системы меняются при интеграции.",
                "warning"));
        }

        if (findings.Count == 0)
        {
            findings.Add(new Finding(
                "ok",
                "Пропусков не найдено",
                "Критерии и сроки зафиксированы — ТЗ можно отдавать исполнителю.",
                "info"));
        }

        var score = Math.Clamp(100 - findings.Count(finding => finding.Severity == "error") * 20
            - findings.Count(finding => finding.Severity == "warning") * 5, 0, 100);
        return new Report(score, findings);
    }

    private static string SectionText(string text, string header)
    {
        var index = text.IndexOf(header, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return string.Empty;
        }

        var start = index + header.Length;
        var next = text.IndexOf("\n## ", start, StringComparison.Ordinal);
        return next < 0 ? text[start..] : text[start..next];
    }

    private static bool ContainsDigits(string text) => text.Any(char.IsDigit);
}
