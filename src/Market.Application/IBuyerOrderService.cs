using Market.Domain;

namespace Market.Application;

/// <summary>
/// История заказов личного кабинета покупателя: список своих заказов, карточка состава — только
/// для чтения, статусы ведёт продавец. Все выборки принадлежность проверяют на сервере —
/// чужой заказ неотличим от несуществующего (404, не 403). Реализация — <c>Market.Infrastructure</c>.
/// </summary>
public interface IBuyerOrderService
{
    /// <summary>Страница заказов вошедшего покупателя.</summary>
    Task<Paged<BuyerOrderItem>> ListAsync(string userId, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Заказ для карточки. <c>null</c>, если заказа нет, он принадлежит другому покупателю или
    /// вошедший ещё не привязан ни к одной клиентской записи.
    /// </summary>
    Task<BuyerOrderDetails?> GetAsync(string userId, int orderId, CancellationToken cancellationToken);
}

/// <summary>Строка списка заказов личного кабинета.</summary>
public sealed record BuyerOrderItem(
    int Id, string Number, DateTime CreatedAtUtc, string SellerName, int LineCount, long TotalKopecks,
    OrderStatus Status, Guid CheckoutReference, int CheckoutPosition, int CheckoutTotal);

/// <summary>
/// Строка состава заказа — снимок товара на момент оформления, не текущее состояние каталога.
/// <see cref="ProductId"/> — <c>null</c>, если товар с тех пор удалён (повторный заказ такую
/// строку положить в корзину не может — ссылки на живой товар нет).
/// </summary>
public sealed record BuyerOrderLine(
    string ProductName, string VariantName, string Sku, long UnitPriceKopecks, int Quantity, long TotalKopecks,
    int? ProductId, int? VariantId, long ListPriceKopecks, long DiscountKopecks);

/// <summary>Одна запись истории статусов — без имени сотрудника, ведущего заказ (это дело продавца, не покупателя).</summary>
public sealed record BuyerOrderStatusEntry(OrderStatus? FromStatus, OrderStatus ToStatus, DateTime CreatedAtUtc);

/// <summary>Карточка заказа личного кабинета — состав, продавец и его условия, история статусов только для чтения.</summary>
public sealed record BuyerOrderDetails(
    int Id, string Number, DateTime CreatedAtUtc, OrderStatus Status, IReadOnlyList<BuyerOrderLine> Lines,
    long TotalKopecks, int SellerId, string SellerName, string SellerSlug, string PaymentTerms, string DeliveryTerms,
    Guid CheckoutReference, IReadOnlyList<BuyerOrderStatusEntry> StatusHistory, string PromoCode, long PromoDiscountKopecks);
