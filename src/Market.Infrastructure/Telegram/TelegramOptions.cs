namespace Market.Infrastructure.Telegram;

/// <summary>
/// Конфигурация бота площадки. <see cref="BotToken"/> и <see cref="WebhookSecret"/> — секреты:
/// в консоли показывается только «задан/не задан», сами значения — только из переменных
/// окружения/user-secrets сервера, не через <c>ISettingsStore</c>.
/// </summary>
public sealed class TelegramOptions
{
    public string? BotToken { get; set; }

    /// <summary>Имя бота без «@» — для диплинка <c>t.me/&lt;имя&gt;?start=&lt;код&gt;</c>. Не секрет, редактируется в консоли.</summary>
    public string? BotName { get; set; }

    /// <summary>Путь вебхука: <c>/telegram/webhook/&lt;секрет&gt;</c>. Несовпадение — 404, не 401/403.</summary>
    public string? WebhookSecret { get; set; }
}
