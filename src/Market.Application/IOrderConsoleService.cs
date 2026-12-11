using Market.Domain;

namespace Market.Application;

/// <summary>
/// Заказы площадки для консоли владельца: список всех продавцов сразу, карточка с историей
/// статусов, смена статуса «по исключению», экспорт текущей выборки. В отличие от
/// <see cref="ISellerOrderService"/> (заказы одного продавца в его кабинете) здесь принадлежность
/// продавцу не фильтрует выборку — консоль видит всех. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IOrderConsoleService
{
    /// <summary>
    /// Страница заказов площадки по фильтру. <paramref name="sort"/> — <c>date</c> (по умолчанию),
    /// <c>total</c>, <c>status</c> или <c>seller</c>; неизвестный ключ — как <c>date</c>.
    /// <paramref name="direction"/> — <c>asc</c> или <c>desc</c> (по умолчанию).
    /// </summary>
    Task<OrderConsolePage> ListAsync(
        OrderConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Заказ для карточки консоли, либо <c>null</c>, если такого заказа нет.</summary>
    Task<OrderConsoleDetails?> GetAsync(int orderId, CancellationToken cancellationToken);

    /// <summary>
    /// Меняет статус заказа от имени сотрудника консоли. Те же переходы, что и в кабинете продавца
    /// (<see cref="Order.ChangeStatus"/>) — консоль не получает больше прав, чем сам продавец,
    /// только вмешивается в его очередь по исключению; смена пишется в историю статусов и в
    /// <see cref="IAuditLog"/>.
    /// </summary>
    Task<OrderConsoleOperationResult> ChangeStatusAsync(
        int orderId, OrderStatus newStatus, string changedByUserId, string changedByUserName,
        CancellationToken cancellationToken);

    /// <summary>Все заказы, подходящие фильтру, без постраничной разбивки — для выгрузки CSV.</summary>
    Task<IReadOnlyList<OrderExportRow>> ExportAsync(OrderConsoleFilter filter, CancellationToken cancellationToken);

    /// <summary>
    /// Все заказы в точном интервале UTC-времени <c>[fromUtcInclusive, toUtcExclusive)</c> — без
    /// постраничной разбивки, для календаря заказов. В отличие от <see cref="OrderConsoleFilter"/>
    /// (даты — календарные <c>DateOnly</c>, снимаемые как границы суток UTC), здесь границы —
    /// точные моменты: календарь считает сутки в своей часовой зоне, не в UTC, и должен передать
    /// уже пересчитанные в UTC значения.
    /// </summary>
    Task<IReadOnlyList<OrderConsoleItem>> ForPeriodAsync(
        DateTime fromUtcInclusive, DateTime toUtcExclusive, OrderStatus? status, int? sellerId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Фильтр списка заказов консоли. Пустое/<c>null</c>-поле — фильтр не применяется.
/// <see cref="CheckoutReference"/> не выставляется формой — им пользуется только ссылка
/// «остальные заказы этого оформления» в самом списке.
/// </summary>
public sealed record OrderConsoleFilter(
    string? Number, DateOnly? DateFromUtc, DateOnly? DateToUtc, OrderStatus? Status, int? SellerId,
    Guid? CheckoutReference);

/// <summary>Одна страница списка заказов консоли — строки и общее число, для постраничного управления.</summary>
public sealed record OrderConsolePage(IReadOnlyList<OrderConsoleItem> Items, int TotalCount);

/// <summary>Строка списка «Заказы» консоли.</summary>
public sealed record OrderConsoleItem(
    int Id, string Number, DateTime CreatedAtUtc, string CustomerName, int SellerId, string SellerName,
    int LineCount, long TotalKopecks, OrderStatus Status, Guid CheckoutReference, int CheckoutPosition,
    int CheckoutTotal);

/// <summary>
/// Строка состава заказа — снимок товара на момент оформления, не текущее состояние каталога.
/// <see cref="ProductSlug"/> — <c>null</c>, если товар с тех пор удалён (ссылки на живой товар нет).
/// </summary>
public sealed record OrderConsoleLine(
    string ProductName, string VariantName, string Sku, long UnitPriceKopecks, int Quantity, long TotalKopecks,
    int? ProductId, string? ProductSlug, long ListPriceKopecks, long DiscountKopecks);

/// <summary>Одна запись истории статусов заказа для карточки консоли.</summary>
public sealed record OrderConsoleStatusEntry(
    OrderStatus? FromStatus, OrderStatus ToStatus, DateTime CreatedAtUtc, string ChangedByDisplayName);

/// <summary>Другой заказ того же оформления — для ссылок «1 из 2» в списке и в карточке.</summary>
public sealed record OrderConsoleSibling(int Id, string Number, string SellerName);

/// <summary>Карточка заказа консоли — три вкладки экрана: основные данные, товары, история статусов.</summary>
public sealed record OrderConsoleDetails(
    int Id, string Number, DateTime CreatedAtUtc, DateTime ConsentAcceptedAtUtc, OrderStatus Status,
    IReadOnlyCollection<OrderStatus> AllowedNextStatuses, int SellerId, string SellerName,
    string CustomerName, string CustomerPhone, string CustomerEmail, string CustomerComment,
    IReadOnlyList<OrderConsoleLine> Lines, long TotalKopecks, Guid CheckoutReference,
    IReadOnlyList<OrderConsoleSibling> CheckoutSiblings, IReadOnlyList<OrderConsoleStatusEntry> StatusHistory,
    string PromoCode, long PromoDiscountKopecks);

/// <summary>Одна строка выгрузки CSV — то же, что строка списка, без служебных полей вроде номера страницы.</summary>
public sealed record OrderExportRow(
    string Number, DateTime CreatedAtUtc, string SellerName, string CustomerName, string CustomerPhone,
    string CustomerEmail, int LineCount, long TotalKopecks, OrderStatus Status, Guid CheckoutReference);

/// <summary>Итог смены статуса заказа консолью.</summary>
public enum OrderConsoleOperationOutcome
{
    Success,
    NotFound,
    InvalidTransition,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятное пользователю сообщение, не текст исключения.
/// </summary>
public sealed record OrderConsoleOperationResult(OrderConsoleOperationOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static OrderConsoleOperationResult Success() => new(OrderConsoleOperationOutcome.Success, []);

    public static OrderConsoleOperationResult NotFound() => new(OrderConsoleOperationOutcome.NotFound, []);

    public static OrderConsoleOperationResult Failure(string error) =>
        new(OrderConsoleOperationOutcome.InvalidTransition, [error]);
}
