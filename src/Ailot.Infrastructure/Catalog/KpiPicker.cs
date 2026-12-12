namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Suggestion of the KPI for the task by its description: the AI model is not connected in the prototype,
/// so the metrics are picked by the transparent keyword buckets. Every suggestion names the signal, the
/// unit, the baseline method and the target hint.
/// </summary>
public static class KpiPicker
{
    /// <summary>Suggested KPI of the task.</summary>
    /// <param name="Metric">Name of the metric.</param>
    /// <param name="Unit">Unit of the metric.</param>
    /// <param name="BaselineHint">How to measure the baseline.</param>
    /// <param name="TargetHint">How to agree on the target.</param>
    /// <param name="Signal">Which words of the brief triggered the suggestion.</param>
    public sealed record Suggestion(string Metric, string Unit, string BaselineHint, string TargetHint, string Signal);

    private static readonly (string[] Keywords, Suggestion Suggestion)[] Buckets =
    [
        (["ответ", "заявк", "поддержк", "обращен"], new Suggestion(
            "Время ответа клиенту",
            "минуты",
            "Среднее время первого ответа по логам CRM за последний месяц.",
            "Цель: сократить время ответа в 2–3 раза, согласуется на диагностике.",
            "ответ на заявку")),
        (["конверс", "продаж", "заказ", "карточк"], new Suggestion(
            "Конверсия в заказ",
            "%",
            "Конверсия из заявки в оплату на текущем процессе.",
            "Цель: +10–15 % к конверсии на тестовом сегменте.",
            "продажи и конверсия")),
        (["ошибк", "брак", "качеств", "проверк"], new Suggestion(
            "Доля ошибок",
            "%",
            "Доля ошибок в проверенной выборке за последний месяц.",
            "Цель: снизить долю ошибок до ≤ 1–2 %.",
            "контроль качества")),
        (["документ", "отчет", "отчёт", "закрыт", "бухгал"], new Suggestion(
            "Время закрытия периода",
            "часы",
            "Сколько часов команда тратит на документы в месяц.",
            "Цель: сократить время закрытия на 30–40 %.",
            "документы и отчётность")),
        (["найм", "кандидат", "hr", "отбор"], new Suggestion(
            "Время первичного отбора",
            "дни",
            "Среднее время от отклика до шортлиста по воронке найма.",
            "Цель: сократить время отбора на 50 %.",
            "найм и отбор")),
        (["затрат", "стоимост", "расход", "бюджет"], new Suggestion(
            "Стоимость обработки обращения",
            "₽",
            "Стоимость обработки одного обращения по данным заказчика.",
            "Цель: снизить стоимость на 20–30 %.",
            "затраты")),
        (["удовлетвор", "nps", "клиент"], new Suggestion(
            "Удовлетворённость клиентов",
            "NPS",
            "NPS или оценка сервиса за последний квартал.",
            "Цель: +10 пунктов NPS на тестовом сегменте.",
            "удовлетворённость")),
    ];

    private static readonly Suggestion Fallback = new(
        "Доля автоматизированных обращений",
        "%",
        "Сколько обращений обрабатывается вручную сейчас, по данным заказчика.",
        "Цель: согласовать долю автоматизации на диагностике.",
        "универсальная метрика");

    /// <summary>Picks up to five KPI suggestions for the task description.</summary>
    public static IReadOnlyList<Suggestion> Suggest(string brief)
    {
        var text = (brief ?? string.Empty).Trim().ToLowerInvariant();
        var suggestions = new List<Suggestion>();
        foreach (var bucket in Buckets)
        {
            if (bucket.Keywords.Any(keyword => text.Contains(keyword, StringComparison.Ordinal)))
            {
                suggestions.Add(bucket.Suggestion);
                if (suggestions.Count == 5)
                {
                    break;
                }
            }
        }

        if (suggestions.Count == 0)
        {
            suggestions.Add(Fallback);
        }

        return suggestions;
    }
}
