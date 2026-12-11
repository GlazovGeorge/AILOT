namespace Market.Domain;

/// <summary>Состояние продавца в цикле саморегистрации и модерации.</summary>
public enum SellerState
{
    /// <summary>Заявка подана, почта подтверждена, владелец ещё не рассмотрел.</summary>
    Pending,

    /// <summary>Одобрен — товары видны на витрине.</summary>
    Active,

    /// <summary>Заявка отклонена владельцем.</summary>
    Rejected,

    /// <summary>Отключён владельцем после одобрения.</summary>
    Blocked,
}
