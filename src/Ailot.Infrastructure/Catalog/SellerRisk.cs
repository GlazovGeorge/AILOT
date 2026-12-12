namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Risk score of the executor by its history: the failed pilots, the open disputes, the active antifraud
/// signals and the verification. The score is a transparent heuristic, not a prediction.
/// </summary>
public static class SellerRisk
{
    /// <summary>Input signals of the risk score.</summary>
    public sealed record Input(
        int ConfirmedPilots,
        int FailedPilots,
        int OpenDisputes,
        int ActiveFraudSignals,
        bool Verified);

    /// <summary>Risk of the executor.</summary>
    /// <param name="Score">Risk from 0 to 100.</param>
    /// <param name="Level">низкий, средний or высокий.</param>
    /// <param name="Reasons">What raised or lowered the score.</param>
    public sealed record Risk(int Score, string Level, IReadOnlyList<string> Reasons);

    /// <summary>Estimates the risk of the executor.</summary>
    public static Risk Estimate(Input input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var score = 10;
        var reasons = new List<string>();
        var failed = Math.Min(input.FailedPilots, 3);
        if (failed > 0)
        {
            score += failed * 15;
            reasons.Add($"провалено пилотов: {input.FailedPilots} (+{failed * 15})");
        }

        if (input.OpenDisputes > 0)
        {
            score += Math.Min(input.OpenDisputes, 3) * 10;
            reasons.Add($"открытых споров: {input.OpenDisputes} (+{Math.Min(input.OpenDisputes, 3) * 10})");
        }

        if (input.ActiveFraudSignals > 0)
        {
            score += Math.Min(input.ActiveFraudSignals, 3) * 25;
            reasons.Add($"активных антифрод-сигналов: {input.ActiveFraudSignals} (+{Math.Min(input.ActiveFraudSignals, 3) * 25})");
        }

        if (input.Verified)
        {
            score -= 10;
            reasons.Add("исполнитель проверен (−10)");
        }
        else
        {
            reasons.Add("исполнитель не прошёл проверку");
        }

        if (input.ConfirmedPilots > 0)
        {
            reasons.Add($"подтверждённых пилотов: {input.ConfirmedPilots}");
        }

        score = Math.Clamp(score, 0, 100);
        var level = score < 25 ? "низкий" : score < 55 ? "средний" : "высокий";
        if (reasons.Count == 0)
        {
            reasons.Add("нет истории сделок — риск базовый");
        }

        return new Risk(score, level, reasons);
    }
}
