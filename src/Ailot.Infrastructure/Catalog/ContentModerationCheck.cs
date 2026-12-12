using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Text check of the moderation queue: looks for risky marketing claims, contacts and links in the
/// item and suggests a verdict. The large language model is not connected in the prototype, so the
/// check is a transparent heuristic; the interface marks it as a model hint of the platform.
/// </summary>
public static class ContentModerationCheck
{
    private static readonly string[] RiskyClaims =
    [
        "гарантированно",
        "100%",
        "100 %",
        "лучший в мире",
        "без рисков",
        "навсегда бесплатно",
        "абсолютно точно",
    ];

    /// <summary>Marker words of the risky claims in the item, if any.</summary>
    public static IReadOnlyList<string> FindMarkers(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var lowered = content.ToLowerInvariant();
        var markers = RiskyClaims.Where(claim => lowered.Contains(claim)).ToList();
        if (lowered.Contains("http://") || lowered.Contains("https://"))
        {
            markers.Add("ссылка");
        }

        if (System.Text.RegularExpressions.Regex.IsMatch(content, @"\+?\d[\d\s\-()]{9,}\d"))
        {
            markers.Add("телефон");
        }

        return markers;
    }

    /// <summary>Builds the hint, the proposed verdict and the score of the item.</summary>
    public static (string Hint, string Verdict, int Score) Evaluate(string content)
    {
        var markers = FindMarkers(content);
        var score = Math.Min(100, markers.Count * 30);
        var verdict = score switch
        {
            0 => "одобрить",
            < 60 => "проверить вручную",
            _ => "отклонить",
        };
        var hint = markers.Count == 0
            ? "Подсказка проверки: явных нарушений не нашла. Решение за модератором."
            : $"Подсказка проверки: найдены маркеры ({string.Join(", ", markers)}). Предлагается: {verdict}.";
        return (hint, verdict, score);
    }

    /// <summary>Runs the check over the whole pending queue of the database.</summary>
    public static async Task<int> RunAsync(AilotDbContext db, CancellationToken cancellationToken = default)
    {
        var pending = await db.ModerationItems
            .Where(item => item.Status == ModerationItemStatus.Pending)
            .ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        foreach (var item in pending)
        {
            var evaluation = Evaluate(item.Content);
            item.SetModelHint(evaluation.Hint, evaluation.Verdict, evaluation.Score, now);
        }

        if (pending.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return pending.Count;
    }
}
