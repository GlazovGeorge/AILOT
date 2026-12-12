namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Estimation of the budget and the term of the task by its brief. The AI model is not connected in the
/// prototype, so the estimate is a transparent heuristic: the keyword check-list of the brief raises the
/// complexity, the complexity sets the price range and the term range.
/// </summary>
public static class BriefEstimator
{
    /// <summary>Complexity signal of the brief: keyword, weight and the assumption it adds.</summary>
    private static readonly (string Keyword, int Weight, string Assumption)[] Signals =
    [
        ("интеграц", 2, "интеграция с системой заказчика"),
        ("1с", 2, "интеграция с 1С"),
        ("api", 1, "внешний API и согласования"),
        ("безопасн", 2, "требования информационной безопасности"),
        ("персональн", 1, "обработка персональных данных (152-ФЗ)"),
        ("отчет", 1, "отчётность и выгрузки"),
        ("телефон", 1, "телефония и каналы связи"),
        ("мобиль", 2, "мобильный канал"),
        ("несколько", 1, "несколько контуров или команд"),
        ("документ", 1, "работа с документами и шаблонами"),
    ];

    /// <summary>Estimate of the brief.</summary>
    /// <param name="Complexity">Complexity score from 1 to 6.</param>
    /// <param name="MinPriceKopecks">Lower bound of the budget, kopecks.</param>
    /// <param name="MaxPriceKopecks">Upper bound of the budget, kopecks.</param>
    /// <param name="MinDays">Lower bound of the term, days.</param>
    /// <param name="MaxDays">Upper bound of the term, days.</param>
    /// <param name="Assumptions">What drove the estimate.</param>
    /// <param name="Note">Honest note about the estimation method.</param>
    public sealed record Estimation(
        int Complexity,
        long MinPriceKopecks,
        long MaxPriceKopecks,
        int MinDays,
        int MaxDays,
        IReadOnlyList<string> Assumptions,
        string Note);

    /// <summary>Estimates the budget and the term by the brief text.</summary>
    public static Estimation Estimate(string brief)
    {
        var text = (brief ?? string.Empty).Trim().ToLowerInvariant();
        var complexity = 1;
        var assumptions = new List<string>();
        foreach (var signal in Signals)
        {
            if (text.Contains(signal.Keyword, StringComparison.Ordinal))
            {
                complexity += signal.Weight;
                assumptions.Add(signal.Assumption);
            }
        }

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        if (words > 80)
        {
            complexity++;
            assumptions.Add("большой объём описания — заложен запас на уточнение");
        }

        complexity = Math.Clamp(complexity, 1, 6);
        if (assumptions.Count == 0)
        {
            assumptions.Add("явных признаков сложности в брифе нет — вилка базовая");
        }

        var basePrice = 120_000L + (complexity - 1) * 90_000L;
        var minDays = 14 + (complexity - 1) * 7;
        return new Estimation(
            complexity,
            basePrice * 100,
            (basePrice + 180_000L) * 100,
            minDays,
            minDays + 7,
            assumptions,
            "Оценка эвристическая по чек-листу брифа: ИИ-модель не подключена, вилку уточняет пилот.");
    }
}
