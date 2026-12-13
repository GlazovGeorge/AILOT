using System.Text.Json;
using System.Text.RegularExpressions;
using Ailot.Application;
using Microsoft.Extensions.Logging;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Classifies the executor's free-text problem into the catalog dictionary. The model proposes the
/// wording when the gateway is configured; a keyword pass over the dictionary is the honest fallback,
/// and an unmatched text stays unbound with a clear flag — the classifier never invents a problem.
/// </summary>
internal sealed partial class ProblemClassifier(
    IAiChatClient chatClient,
    IProblemCatalogQueries catalog,
    ILogger<ProblemClassifier> logger) : IProblemClassifier
{
    /// <inheritdoc />
    public async Task<ProblemClassification> ClassifyAsync(
        string freeText, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(freeText);
        var text = freeText.Trim();

        var problems = await catalog.GetProblemsAsync(onlyActive: true, cancellationToken);

        if (chatClient.IsConfigured)
        {
            var classification = await TryClassifyWithModelAsync(text, problems, cancellationToken);
            if (classification is not null)
            {
                return classification;
            }
        }

        return ClassifyByKeywords(text, problems);
    }

    private async Task<ProblemClassification?> TryClassifyWithModelAsync(
        string text, IReadOnlyList<ProblemTypeItem> problems, CancellationToken cancellationToken)
    {
        try
        {
            const string systemPrompt = """
                Ты — классификатор проблем для каталога решений. Отнеси описание проблемы к одной из
                проблем словаря. Отвечай только одним JSON-объектом без markdown и без текста вокруг:
                {"problemKey":"ключ из словаря или null","areaName":"область из словаря или null","suggestedDescription":"формулировка проблемы для карточки каталога, 1-2 предложения, по-русски"}
                Ключ бери СТРОГО из словаря, ничего не выдумывай; если подходящей проблемы нет — null.
                """;
            var dictionary = string.Join(
                '\n',
                problems.Select(problem =>
                    $"- {problem.Key} | {problem.Name} | {problem.AreaName} | {problem.Description}"));
            var userPrompt = $"Словарь проблем:\n{dictionary}\n\nОписание исполнителя:\n{text}";

            var rawAnswer = await chatClient.CompleteAsync(systemPrompt, userPrompt, 300, cancellationToken);
            var json = ExtractJsonObject(rawAnswer);
            if (json is null)
            {
                return null;
            }

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var problemKey = ReadString(root, "problemKey");
            if (string.IsNullOrWhiteSpace(problemKey))
            {
                return null;
            }

            var problem = problems.FirstOrDefault(candidate =>
                candidate.Key.Equals(problemKey.Trim(), StringComparison.OrdinalIgnoreCase));
            if (problem is null)
            {
                logger.LogWarning("The model proposed an unknown problem key; falling back to keywords.");
                return null;
            }

            var suggested = ReadString(root, "suggestedDescription");
            var suggestedText = string.IsNullOrWhiteSpace(suggested) ? problem.Description : suggested.Trim();
            return new ProblemClassification(
                problem.Id, problem.Key, problem.AreaName, suggestedText, IsDictionaryMatch: true, ModelGenerated: true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "The model classification failed; falling back to keywords.");
            return null;
        }
    }

    private static ProblemClassification ClassifyByKeywords(
        string text, IReadOnlyList<ProblemTypeItem> problems)
    {
        var textTokens = Tokenize(text);
        ProblemTypeItem? best = null;
        var bestScore = 0;
        foreach (var problem in problems)
        {
            var haystack = Tokenize(
                problem.Name + " " + problem.Description + " " + problem.AreaName + " " + problem.Key.Replace('-', ' '));
            var score = textTokens.Count(haystack.Contains);
            if (score > bestScore)
            {
                best = problem;
                bestScore = score;
            }
        }

        return best is null
            ? new ProblemClassification(null, null, null, text, IsDictionaryMatch: false, ModelGenerated: false)
            : new ProblemClassification(
                best.Id, best.Key, best.AreaName, best.Description, IsDictionaryMatch: true, ModelGenerated: false);
    }

    private static HashSet<string> Tokenize(string text) =>
        Letters().Matches(text.ToLowerInvariant())
            .Select(match => match.Value)
            .Where(token => token.Length >= 3)
            .ToHashSet(StringComparer.Ordinal);

    /// <summary>First balanced JSON object of the answer; <c>null</c> when there is none.</summary>
    private static string? ExtractJsonObject(string answer)
    {
        var start = answer.IndexOf('{');
        if (start < 0)
        {
            return null;
        }

        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var index = start; index < answer.Length; index++)
        {
            var character = answer[index];
            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (character == '\\')
                {
                    escaped = true;
                }
                else if (character == '"')
                {
                    inString = false;
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    inString = true;
                    break;
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    if (depth == 0)
                    {
                        return answer[start..(index + 1)];
                    }

                    break;
            }
        }

        return null;
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;

    [GeneratedRegex("[a-zа-яё0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex Letters();
}
