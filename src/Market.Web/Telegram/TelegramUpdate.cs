using System.Text.Json.Serialization;

namespace Market.Web.Telegram;

/// <summary>
/// Тело вебхука <c>POST /telegram/webhook/{secret}</c> — только то, что нужно для команды
/// <c>/start &lt;код&gt;</c>, не полная схема Bot API Update.
/// </summary>
public sealed record TelegramUpdate([property: JsonPropertyName("message")] TelegramMessage? Message);

public sealed record TelegramMessage(
    [property: JsonPropertyName("chat")] TelegramChat Chat,
    [property: JsonPropertyName("text")] string? Text);

public sealed record TelegramChat([property: JsonPropertyName("id")] long Id);
