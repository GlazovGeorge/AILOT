using System.Text.Json.Serialization;

namespace Market.Infrastructure.Telegram;

/// <summary>Общая форма ответа Bot API — <c>{ ok, description }</c> для всех методов, используемых здесь.</summary>
internal sealed class TelegramApiResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("result")]
    public TelegramWebhookInfo? Result { get; set; }
}

/// <summary>Часть ответа <c>getWebhookInfo</c>, нужная консоли.</summary>
internal sealed class TelegramWebhookInfo
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("last_error_message")]
    public string? LastErrorMessage { get; set; }

    [JsonPropertyName("pending_update_count")]
    public int PendingUpdateCount { get; set; }
}
