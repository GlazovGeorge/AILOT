using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Market.Application;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Telegram;

/// <inheritdoc cref="ITelegramNotifier"/>
internal sealed class HttpTelegramNotifier(HttpClient httpClient, ILogger<HttpTelegramNotifier> logger) : ITelegramNotifier
{
    public async Task<bool> SendAsync(long chatId, string text, CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync(
                "sendMessage", new TelegramSendMessageRequest(chatId, text), cancellationToken);
            var payload = await response.Content.ReadFromJsonAsync<TelegramApiResponse>(cancellationToken);
            if (payload is { Ok: true })
            {
                return true;
            }

            logger.LogWarning("Telegram sendMessage не удался: {Description}", payload?.Description ?? response.StatusCode.ToString());
            return false;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Telegram sendMessage: сбой сети.");
            return false;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Telegram sendMessage: таймаут.");
            return false;
        }
    }

    // Bot API ждёт snake_case в теле запроса — System.Text.Json без атрибута написал бы "ChatId".
    private sealed class TelegramSendMessageRequest(long chatId, string text)
    {
        [JsonPropertyName("chat_id")]
        public long ChatId { get; } = chatId;

        [JsonPropertyName("text")]
        public string Text { get; } = text;
    }
}
