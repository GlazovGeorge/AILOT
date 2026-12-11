namespace Market.Domain;

/// <summary>
/// Как товар попадает к покупателю: со склада (наличие определяет остаток) или под заказ
/// (изготавливается или поставляется после заказа — остаток не важен, важен срок).
/// </summary>
public enum AvailabilityMode
{
    /// <summary>Со склада: в наличии, пока остаток больше нуля.</summary>
    InStock,

    /// <summary>Под заказ: заказать можно всегда, срок — <c>LeadTimeDays</c>, если задан.</summary>
    MadeToOrder,
}
