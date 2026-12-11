using Market.Domain;

namespace Market.Application;

/// <summary>
/// Заказы кабинета продавца: список своих заказов, карточка состава, смена статуса, счётчик
/// новых для кабинета. Все выборки принадлежность проверяют на сервере — чужой заказ
/// неотличим от несуществующего. Полный список заказов площадки — забота консоли владельца,
/// не этого контракта. Реализация — <c>Market.Infrastructure</c>.
/// </summary>
public interface ISellerOrderService
{
    /// <summary>Страница заказов продавца, опционально отфильтрованная по статусу.</summary>
    Task<Paged<SellerOrderItem>> ListAsync(
        string sellerUserId, OrderStatus? status, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Заказ для карточки. <c>null</c>, если заказа нет или он принадлежит другому продавцу —
    /// оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<SellerOrderDetails?> GetAsync(string sellerUserId, int orderId, CancellationToken cancellationToken);

    /// <summary>
    /// Меняет статус заказа. <see cref="SellerOrderOperationOutcome.InvalidTransition"/> —
    /// переход запрещён доменом (<see cref="Order.ChangeStatus"/>) — подделанная отправка формы,
    /// не обычный путь пользователя: экран не рисует кнопку недопустимого перехода.
    /// </summary>
    Task<SellerOrderOperationResult> ChangeStatusAsync(
        string sellerUserId, int orderId, OrderStatus newStatus, string? changedByUserId,
        CancellationToken cancellationToken);

    /// <summary>Число заказов продавца в статусе <see cref="OrderStatus.New"/> — для кабинета.</summary>
    Task<int> GetNewOrderCountAsync(string sellerUserId, CancellationToken cancellationToken);
}

/// <summary>Строка списка заказов кабинета.</summary>
public sealed record SellerOrderItem(
    int Id, string Number, DateTime CreatedAtUtc, string CustomerName, int LineCount, long TotalKopecks, OrderStatus Status);

/// <summary>Строка состава заказа — снимок товара на момент оформления, не текущее состояние каталога.</summary>
public sealed record SellerOrderLine(
    string ProductName, string VariantName, string Sku, long UnitPriceKopecks, int Quantity, long TotalKopecks,
    long ListPriceKopecks, long DiscountKopecks);

/// <summary>Карточка заказа кабинета — состав, контакты покупателя, допустимые следующие статусы.</summary>
public sealed record SellerOrderDetails(
    int Id, string Number, DateTime CreatedAtUtc, OrderStatus Status, IReadOnlyCollection<OrderStatus> AllowedNextStatuses,
    string CustomerName, string CustomerPhone, string CustomerEmail, string CustomerComment,
    IReadOnlyList<SellerOrderLine> Lines, long TotalKopecks, string PromoCode, long PromoDiscountKopecks);

/// <summary>Итог смены статуса.</summary>
public enum SellerOrderOperationOutcome
{
    Success,
    NotFound,
    InvalidTransition,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятное пользователю сообщение, не текст исключения.
/// </summary>
public sealed record SellerOrderOperationResult(SellerOrderOperationOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static SellerOrderOperationResult Success() => new(SellerOrderOperationOutcome.Success, []);

    public static SellerOrderOperationResult NotFound() => new(SellerOrderOperationOutcome.NotFound, []);

    public static SellerOrderOperationResult Failure(string error) =>
        new(SellerOrderOperationOutcome.InvalidTransition, [error]);
}
