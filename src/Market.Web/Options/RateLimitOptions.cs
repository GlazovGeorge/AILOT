namespace Market.Web.Options;

/// <summary>
/// Ограничение частоты по IP. Раздел конфигурации <c>RateLimit</c>. Обычная динамика —
/// токен-бакет ~10 запросов/сек со всплеском до 20; <c>/advice</c> — отдельный, заметно
/// более жёсткий предел (предел одновременных обращений — рядом с самим внешним вызовом,
/// раздел конфигурации <c>Advice</c>).
/// </summary>
public sealed class RateLimitOptions
{
    /// <summary>Токенов пополняется в секунду для обычной динамики.</summary>
    public int PermitLimit { get; set; } = 10;

    /// <summary>Максимальный запас токенов (потолок всплеска) для обычной динамики.</summary>
    public int BurstLimit { get; set; } = 20;

    /// <summary>Токенов пополняется за окно для <c>/advice</c>.</summary>
    public int AdvicePermitLimit { get; set; } = 1;

    /// <summary>Ширина окна пополнения для <c>/advice</c>, секунды.</summary>
    public int AdviceWindowSeconds { get; set; } = 10;

    /// <summary>Максимальный запас токенов (потолок всплеска) для <c>/advice</c>.</summary>
    public int AdviceBurstLimit { get; set; } = 2;

    /// <summary>Токенов пополняется за окно для регистрации продавца — заметно жёстче обычной динамики.</summary>
    public int RegistrationPermitLimit { get; set; } = 1;

    /// <summary>Ширина окна пополнения для регистрации, секунды.</summary>
    public int RegistrationWindowSeconds { get; set; } = 60;

    /// <summary>Максимальный запас токенов (потолок всплеска) для регистрации.</summary>
    public int RegistrationBurstLimit { get; set; } = 3;

    /// <summary>Токенов пополняется за окно для оформления заказа (форма без регистрации).</summary>
    public int OrderPermitLimit { get; set; } = 2;

    /// <summary>Ширина окна пополнения для оформления заказа, секунды.</summary>
    public int OrderWindowSeconds { get; set; } = 60;

    /// <summary>Максимальный запас токенов (потолок всплеска) для оформления заказа.</summary>
    public int OrderBurstLimit { get; set; } = 5;

    /// <summary>
    /// Токенов пополняется за окно для вебхука бота — свой предел, не общая динамика: серверы
    /// Telegram обращаются часто и легитимно, а подбор секрета из пути — отдельная угроза,
    /// которую нельзя делить с лимитом браузерного трафика.
    /// </summary>
    public int TelegramWebhookPermitLimit { get; set; } = 20;

    /// <summary>Ширина окна пополнения для вебхука бота, секунды.</summary>
    public int TelegramWebhookWindowSeconds { get; set; } = 10;

    /// <summary>Максимальный запас токенов (потолок всплеска) для вебхука бота.</summary>
    public int TelegramWebhookBurstLimit { get; set; } = 40;
}
