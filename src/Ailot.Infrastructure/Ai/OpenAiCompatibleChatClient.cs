using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ailot.Application;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Ai;

/// <summary>
/// One call to the owner's OpenAI-compatible gateway: a system message, a user message, the model from
/// the settings and a zero temperature. The prompt text and the token never reach the log; a failure is
/// an exception with a sentence the analysis screen can show as the reason of a failed run.
/// </summary>
internal sealed class OpenAiCompatibleChatClient(
    HttpClient httpClient,
    IOptions<AiOptions> options,
    ILogger<OpenAiCompatibleChatClient> logger) : IAiChatClient
{
    /// <inheritdoc />
    public bool IsConfigured => true;

    /// <inheritdoc />
    public async Task<string> CompleteAsync(
        string systemPrompt, string userPrompt, int maxOutputTokens, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(systemPrompt);
        ArgumentException.ThrowIfNullOrWhiteSpace(userPrompt);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxOutputTokens, 1);

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        budget.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        // An explicit serializable body: the gateway speaks the OpenAI dialect, where the output limit
        // is "max_tokens" and messages have "role" and "content" keys.
        var payload = new Dictionary<string, object?>
        {
            ["model"] = options.Value.Model,
            ["messages"] = new object[]
            {
                new Dictionary<string, string> { ["role"] = "system", ["content"] = systemPrompt },
                new Dictionary<string, string> { ["role"] = "user", ["content"] = userPrompt },
            },
            ["temperature"] = 0,
            ["max_tokens"] = maxOutputTokens,
        };

        if (!string.IsNullOrWhiteSpace(options.Value.ReasoningEffort))
        {
            // Provider-specific knob: some gateways let a model spend the whole answer budget on hidden
            // reasoning and return empty content. It is a setting because gateways differ.
            payload["reasoning_effort"] = options.Value.ReasoningEffort;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, BuildCompletionsUri())
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.Token);

        try
        {
            using var response = await httpClient.SendAsync(request, budget.Token);
            if (!response.IsSuccessStatusCode)
            {
                // The body of an error answer is not logged: it may echo the prompt.
                logger.LogWarning("AI gateway answered with status {StatusCode}.", (int)response.StatusCode);
                throw new InvalidOperationException($"Шлюз ИИ ответил ошибкой {(int)response.StatusCode}.");
            }

            var body = await response.Content.ReadAsStringAsync(budget.Token);
            return ReadAnswer(body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(
                "AI gateway did not answer within {TimeoutSeconds} seconds.", options.Value.TimeoutSeconds);
            throw new InvalidOperationException("Шлюз ИИ не ответил за отведённое время.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "AI gateway is unreachable.");
            throw new InvalidOperationException("Шлюз ИИ недоступен.", exception);
        }
    }

    private Uri BuildCompletionsUri() =>
        new($"{options.Value.Address.TrimEnd('/')}/chat/completions", UriKind.Absolute);

    private static string ReadAnswer(string body)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Шлюз ИИ вернул неразборчивый ответ.", exception);
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty("choices", out var choices) ||
                choices.ValueKind != JsonValueKind.Array ||
                choices.GetArrayLength() == 0 ||
                !choices[0].TryGetProperty("message", out var message) ||
                !message.TryGetProperty("content", out var content) ||
                content.GetString() is not { Length: > 0 } answer)
            {
                throw new InvalidOperationException("Шлюз ИИ вернул пустой ответ.");
            }

            return answer;
        }
    }
}
