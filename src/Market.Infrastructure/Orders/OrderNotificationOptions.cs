namespace Market.Infrastructure.Orders;

/// <summary>
/// Настройки уведомлений о заказе. Раздел конфигурации <c>OrderNotifications</c>.
/// </summary>
public sealed class OrderNotificationOptions
{
    /// <summary>
    /// Адрес для копии каждого заказа. Не задан — копии не отправляются, это обычный режим
    /// разработки, не ошибка.
    /// </summary>
    public string? OwnerEmail { get; set; }
}
