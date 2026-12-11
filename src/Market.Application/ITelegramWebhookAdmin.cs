namespace Market.Application;

/// <summary>
/// Административные вызовы Bot API, не связанные с отправкой уведомлений — отдельно от
/// <see cref="ITelegramNotifier"/>, потому что нужны только странице консоли «Настройки → Telegram»
/// (критичные действия — с аудитом на стороне вызывающей).
/// </summary>
public interface ITelegramWebhookAdmin
{
    /// <summary>Регистрирует адрес вебхука в Bot API.</summary>
    Task<TelegramWebhookAdminResult> SetWebhookAsync(string webhookUrl, CancellationToken cancellationToken);

    /// <summary>Читает у Bot API, какой адрес вебхука сейчас зарегистрирован и есть ли по нему ошибки.</summary>
    Task<TelegramWebhookAdminResult> GetWebhookInfoAsync(CancellationToken cancellationToken);
}

/// <summary>Итог административного вызова. <see cref="Description"/> — текст для владельца, без ПДн.</summary>
public sealed record TelegramWebhookAdminResult(bool Succeeded, string Description);
