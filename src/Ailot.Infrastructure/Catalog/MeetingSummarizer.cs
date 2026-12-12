using System.Text;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Extraction of the summary from a meeting transcript. The speech model is not connected in the
/// prototype: the decisions and the next steps are recognised by the transparent keyword phrases, so the
/// result can be checked against the meeting text.
/// </summary>
public static class MeetingSummarizer
{
    private static readonly string[] DecisionMarkers =
    [
        "решили", "договорились", "принято", "утвердили", "согласовали", "постановили",
    ];

    private static readonly string[] StepMarkers =
    [
        "нужно", "необходимо", "сделать", "подготовить", "запустить", "собрать",
        "ответственный", "срок", "до конца", "к следующей", "согласовать",
    ];

    /// <summary>Extracts the decisions and the next steps from the transcript.</summary>
    public static Ailot.Domain.MeetingSummary Extract(string transcript)
    {
        var sentences = SplitSentences(transcript ?? string.Empty);
        var decisions = new List<string>();
        var steps = new List<string>();
        foreach (var sentence in sentences)
        {
            var lower = sentence.ToLowerInvariant();
            if (decisions.Count < 8 && DecisionMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal)))
            {
                decisions.Add(sentence);
                continue;
            }

            if (steps.Count < 10 && StepMarkers.Any(marker => lower.Contains(marker, StringComparison.Ordinal)))
            {
                steps.Add(sentence);
            }
        }

        var builder = new StringBuilder();
        builder.AppendLine(decisions.Count == 0 ? "Решения: явных решений не зафиксировано." : "Решения: " + string.Join(" · ", decisions));
        builder.AppendLine(steps.Count == 0 ? "Следующие шаги: явных шагов не зафиксировано." : "Следующие шаги: " + string.Join(" · ", steps));
        return new Ailot.Domain.MeetingSummary
        {
            Text = builder.ToString().Trim(),
            Decisions = decisions,
            Steps = steps,
        };
    }

    private static IReadOnlyList<string> SplitSentences(string transcript)
    {
        var normalized = transcript
            .Replace("!", ".", StringComparison.Ordinal)
            .Replace("?", ".", StringComparison.Ordinal);
        return normalized
            .Split(['.', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(sentence => sentence.Length >= 5)
            .Select(sentence => sentence.Length > 200 ? sentence[..200] : sentence)
            .ToList();
    }
}
