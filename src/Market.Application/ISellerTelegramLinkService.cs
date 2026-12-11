namespace Market.Application;

/// <summary>
/// Привязка Telegram к продавцу — код из кабинета, подтверждение из вебхука бота. Регистрацией
/// и отправкой уведомлений не занимается: то — <see cref="ITelegramNotifier"/> и вебхук отдельно.
/// </summary>
public interface ISellerTelegramLinkService
{
    /// <summary>Профиль привязки для кабинета — привязан ли чат, ждёт ли код подтверждения.</summary>
    Task<SellerTelegramLinkStatus?> GetStatusAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>Заводит новый одноразовый код (15 минут), затирая прежний, если он ещё не погашен.</summary>
    Task<SellerTelegramLinkCode?> IssueLinkCodeAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>Отвязывает бота от продавца.</summary>
    Task UnlinkAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Вызывается вебхуком по команде <c>/start &lt;код&gt;</c>: находит продавца с этим непогашенным
    /// кодом и привязывает чат. Код не найден/просрочен — тихо ничего не делает (вебхук не различает
    /// это от чужого текста боту).
    /// </summary>
    Task<bool> ConfirmLinkAsync(string code, long chatId, CancellationToken cancellationToken);
}

/// <summary>Текущее состояние привязки для отображения в кабинете.</summary>
public sealed record SellerTelegramLinkStatus(bool Linked, string? PendingCode, DateTime? PendingCodeExpiresAtUtc);

/// <summary>Новый код привязки и готовая диплинк-ссылка на бота (пусто, если имя бота не настроено).</summary>
public sealed record SellerTelegramLinkCode(string Code, string? DeepLink, DateTime ExpiresAtUtc);
