namespace Market.Domain;

/// <summary>Статус заказа-заявки — ведёт продавец в кабинете. Остаток товара не связан со статусом.</summary>
public enum OrderStatus
{
    /// <summary>Только что оформлен, продавец ещё не смотрел.</summary>
    New,

    /// <summary>Продавец принял заказ в работу.</summary>
    Accepted,

    /// <summary>Заказ выполнен.</summary>
    Completed,

    /// <summary>Заказ отменён — конечное состояние, как и <see cref="Completed"/>.</summary>
    Cancelled,
}
