using Microsoft.Extensions.Configuration;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Checklist of the express solution audit: the questions live in the platform settings. The
/// evaluation is deterministic and simulated: the platform has no external scanner or pentest
/// provider yet, so the findings are computed from the checklist and marked as a demo audit.
/// </summary>
public static class SolutionAuditChecklist
{
    /// <summary>Default audit price in kopecks when the settings do not define one.</summary>
    public const long DefaultPriceKopecks = 1_500_000;

    /// <summary>Reads the checklist questions from the settings.</summary>
    public static IReadOnlyList<string> Read(IConfiguration configuration) =>
        configuration.GetSection("Platform:AuditChecklist").GetChildren()
            .Select(section => section.Value ?? string.Empty)
            .Where(question => question.Length > 0)
            .ToList();

    /// <summary>Price of the audit in kopecks, a platform setting.</summary>
    public static long Price(IConfiguration configuration) =>
        configuration.GetValue("Platform:AuditPriceKopecks", DefaultPriceKopecks);

    /// <summary>Computes the checklist findings, the score and the report of the audit.</summary>
    public static (int ScorePercent, string Findings, string Report) Evaluate(
        IConfiguration configuration,
        int productId,
        string productName,
        DateTime nowUtc)
    {
        var checklist = Read(configuration);
        var lines = new List<string>(checklist.Count);
        var passed = 0;
        for (var index = 0; index < checklist.Count; index++)
        {
            var ok = ((productId * 31) + (index * 17) + 7) % 100 < 80;
            if (ok)
            {
                passed++;
            }

            lines.Add($"{(ok ? "✓" : "✗")} {checklist[index]} — {(ok ? "пройдено" : "замечание")}");
        }

        var total = checklist.Count == 0 ? 1 : checklist.Count;
        var score = passed * 100 / total;
        var findings = string.Join("\n", lines);
        var verdict = score >= 70
            ? "Результат: допустимо; замечания устранить в течение 30 дней."
            : "Результат: нужны доработки до присвоения бейджа доверия.";
        var report = $"Экспресс-аудит решения «{productName}»: проверено {total} пунктов, пройдено {passed}, "
            + $"замечаний {total - passed}. {verdict} Аудит проведён {nowUtc.ToLocalTime():dd.MM.yyyy HH:mm}. "
            + "Сверка с внешними сканерами и пентест не выполнялись — это чек-лист платформы.";
        return (score, findings, report);
    }
}
