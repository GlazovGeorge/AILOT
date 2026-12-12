namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Probability forecast of the pilot by the historical signals of the platform. The ML model is not
/// connected in the prototype: the score is a transparent heuristic over the similar pilots and the
/// readiness of this pilot, and it never pretends to be a guarantee.
/// </summary>
public static class PilotForecast
{
    /// <summary>Input signals of the forecast.</summary>
    public sealed record Input(
        bool HasBaseline,
        bool HasKpiThreshold,
        int StagesDone,
        int StageCount,
        int ConfirmedPilots,
        int FailedPilots,
        bool ExecutorVerified);

    /// <summary>Forecast of the pilot.</summary>
    /// <param name="Probability">Probability of the success, percent.</param>
    /// <param name="Level">высокая, средняя or низкая.</param>
    /// <param name="Factors">What moved the score.</param>
    /// <param name="Disclaimer">Honest note about the method.</param>
    public sealed record Forecast(int Probability, string Level, IReadOnlyList<string> Factors, string Disclaimer);

    /// <summary>Estimates the probability of the pilot success.</summary>
    public static Forecast Estimate(Input input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var score = 50;
        var factors = new List<string>();
        if (input.HasBaseline)
        {
            score += 15;
            factors.Add("baseline зафиксирован (+15)");
        }
        else
        {
            factors.Add("baseline не зафиксирован — база для замера не определена");
        }

        if (input.HasKpiThreshold)
        {
            score += 15;
            factors.Add("порог KPI согласован (+15)");
        }
        else
        {
            factors.Add("порог KPI не согласован");
        }

        if (input.StagesDone >= 3)
        {
            score += 10;
            factors.Add($"пройдено этапов {input.StagesDone} из {input.StageCount} (+10)");
        }
        else if (input.StagesDone > 0)
        {
            factors.Add($"пройдено этапов {input.StagesDone} из {input.StageCount}");
        }

        var history = Math.Clamp((input.ConfirmedPilots - input.FailedPilots) * 5, -20, 15);
        score += history;
        factors.Add($"похожие пилоты: подтверждено {input.ConfirmedPilots}, провалено {input.FailedPilots} ({(history >= 0 ? "+" : string.Empty)}{history})");

        if (input.ExecutorVerified)
        {
            score += 10;
            factors.Add("исполнитель проверен (+10)");
        }

        score = Math.Clamp(score, 5, 95);
        var level = score >= 70 ? "высокая" : score >= 45 ? "средняя" : "низкая";
        return new Forecast(
            score,
            level,
            factors,
            "Историческая эвристика по похожим пилотам, а не гарантия: результат подтверждается замером KPI, сомнения решает арбитр.");
    }
}
