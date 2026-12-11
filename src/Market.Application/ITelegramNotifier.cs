namespace Market.Application;

/// <summary>
/// Второй канал уведомления о заказе, не замена почте. Реализация — в <c>Market.Infrastructure</c>;
/// без настроенного токена бота используется журналирующая заглушка, как у почты.
/// </summary>
public interface ITelegramNotifier
{
    /// <summary>Отправляет сообщение в чат. <c>false</c> — не удалось, вызывающая сторона решает, логировать ли.</summary>
    Task<bool> SendAsync(long chatId, string text, CancellationToken cancellationToken);
}
