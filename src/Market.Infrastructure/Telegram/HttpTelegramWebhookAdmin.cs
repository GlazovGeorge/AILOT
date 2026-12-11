using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Telegram;

/// <inheritdoc cref="ITelegramWebhookAdmin"/>
internal sealed class HttpTelegramWebhookAdmin(HttpClient httpClient, ILogger<HttpTelegramWebhookAdmin> logger)
    : ITelegramWebhookAdmin
{
    public async Task<TelegramWebhookAdminResult> SetWebhookAsync(string webhookUrl, CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync(
                "setWebhook", new TelegramSetWebhookRequest(webhookUrl), cancellationToken);
            var payload = await response.Content.ReadFromJsonAsync<TelegramApiResponse>(cancellationToken);
            return payload is { Ok: true }
                ? new TelegramWebhookAdminResult(true, "Вебхук установлен.")
                : new TelegramWebhookAdminResult(false, payload?.Description ?? "Bot API не ответило.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Telegram setWebhook: сбой сети.");
            return new TelegramWebhookAdminResult(false, "Сбой сети при обращении к Bot API.");
        }
    }

    public async Task<TelegramWebhookAdminResult> GetWebhookInfoAsync(CancellationToken cancellationToken)
    {
        try
        {
            var payload = await httpClient.GetFromJsonAsync<TelegramApiResponse>("getWebhookInfo", cancellationToken);
            if (payload is not { Ok: true, Result: { } info })
            {
                return new TelegramWebhookAdminResult(false, payload?.Description ?? "Bot API не ответило.");
            }

            var description = string.IsNullOrEmpty(info.Url)
                ? "Вебхук не установлен."
                : $"Адрес: {info.Url}. В очереди: {info.PendingUpdateCount}."
                    + (string.IsNullOrEmpty(info.LastErrorMessage) ? string.Empty : $" Последняя ошибка: {info.LastErrorMessage}.");
            return new TelegramWebhookAdminResult(true, description);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Telegram getWebhookInfo: сбой сети.");
            return new TelegramWebhookAdminResult(false, "Сбой сети при обращении к Bot API.");
        }
    }

    private sealed class TelegramSetWebhookRequest(string url)
    {
        [JsonPropertyName("url")]
        public string Url { get; } = url;
    }
}
