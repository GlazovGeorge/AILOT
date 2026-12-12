using System.Text;
using Ailot.Domain;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Generator of the technical task draft from the saved task draft: the goal, the problems, the solution
/// directions, the expected result, the stages, the requirements and the acceptance criteria. The AI
/// model is not connected in the prototype, so the text is a transparent template over the brief.
/// </summary>
public static class TzGenerator
{
    /// <summary>Builds the technical task draft of the saved task draft.</summary>
    public static string Generate(TaskDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var problems = SplitLines(draft.Problems);
        var directions = SplitLines(draft.Directions);
        var builder = new StringBuilder();
        builder.AppendLine($"# Техническое задание: {draft.Title}");
        builder.AppendLine();
        builder.AppendLine("## 1. Цель");
        builder.AppendLine($"Решить задачу: {draft.Title}.");
        builder.AppendLine();
        builder.AppendLine("## 2. Проблемы, которые решаем");
        if (problems.Count == 0)
        {
            builder.AppendLine("- Проблемы не отмечены в брифе — уточнить на диагностике.");
        }
        else
        {
            foreach (var problem in problems)
            {
                builder.AppendLine($"- {problem}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## 3. Предлагаемое решение");
        if (directions.Count == 0)
        {
            builder.AppendLine("- Направления решения не отмечены — подобрать на диагностике.");
        }
        else
        {
            foreach (var direction in directions)
            {
                builder.AppendLine($"- {direction}");
            }
        }

        builder.AppendLine();
        builder.AppendLine("## 4. Ожидаемый результат");
        builder.AppendLine(string.IsNullOrWhiteSpace(draft.Potential)
            ? "- Согласовать KPI на диагностике."
            : $"- {draft.Potential}.");
        builder.AppendLine();
        builder.AppendLine("## 5. Объём работ и этапы");
        builder.AppendLine("- Подготовка данных и доступов заказчика.");
        builder.AppendLine("- Настройка решения на данных и процессах заказчика.");
        builder.AppendLine("- Пилот на ограниченном контуре с замером baseline.");
        builder.AppendLine("- Замер KPI, приёмка и перевод пилота в кейс.");
        builder.AppendLine();
        builder.AppendLine("## 6. Требования и ограничения");
        builder.AppendLine("- Персональные данные обрабатываются по 152-ФЗ, доступ — по ролям.");
        builder.AppendLine("- Деньги двигаются через эскроу; приёмка — по подтверждённому KPI.");
        builder.AppendLine("- Результат подтверждается протоколом замера обеими сторонами.");
        builder.AppendLine();
        builder.AppendLine("## 7. Критерии приёмки");
        builder.AppendLine("- KPI достигнут и подтверждён протоколом замера.");
        builder.AppendLine("- Пилот переведён в кейс после подтверждения результата.");
        builder.AppendLine();
        builder.AppendLine("_Черновик сформирован площадкой по брифу: ИИ-модель не подключена, текст шаблонный и правится вручную._");
        return builder.ToString().Trim();
    }

    private static IReadOnlyList<string> SplitLines(string text) => text
        .Split(['\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(line => line.Length > 0)
        .ToList();
}
