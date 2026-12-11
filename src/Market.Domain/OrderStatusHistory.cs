namespace Market.Domain;

/// <summary>
/// Строка истории статусов заказа — пишется при создании заказа и при каждой смене статуса
/// (<see cref="Order.ChangeStatus"/>), в той же транзакции. Создаётся только заказом-владельцем.
/// </summary>
public sealed class OrderStatusHistory
{
    private OrderStatusHistory()
    {
    }

    internal OrderStatusHistory(Order order, OrderStatus? fromStatus, OrderStatus toStatus, string? changedByUserId)
    {
        Order = order ?? throw new ArgumentNullException(nameof(order));
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        CreatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Идентификатор в БД.</summary>
    public int Id { get; private set; }

    /// <summary>Идентификатор заказа-владельца.</summary>
    public int OrderId { get; private set; }

    /// <summary>Заказ, к которому относится запись.</summary>
    public Order Order { get; private set; } = null!;

    /// <summary>Статус до смены. <c>null</c> для самой первой строки — заказ только что создан.</summary>
    public OrderStatus? FromStatus { get; private set; }

    /// <summary>Статус после смены.</summary>
    public OrderStatus ToStatus { get; private set; }

    /// <summary>
    /// Учётная запись, сменившая статус. <c>null</c>, когда смену вызвал не человек (создание заказа
    /// покупателем без входа, служебная операция).
    /// </summary>
    public string? ChangedByUserId { get; private set; }

    /// <summary>Момент записи.</summary>
    public DateTime CreatedAtUtc { get; private set; }
}
