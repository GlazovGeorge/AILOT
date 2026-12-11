namespace Market.Domain;

/// <summary>Статус отзыва — ведёт владелец площадки (модерация).</summary>
public enum ReviewStatus
{
    /// <summary>Отправлен покупателем, ещё не рассмотрен.</summary>
    Pending,

    /// <summary>Опубликован — виден на карточке товара.</summary>
    Published,

    /// <summary>Скрыт владельцем — не виден на витрине, остаётся в консоли.</summary>
    Hidden,
}
