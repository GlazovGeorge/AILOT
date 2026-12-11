using Market.Domain;

namespace Market.Application;

/// <summary>
/// Чтение заказов — для страницы «заказ принят» и кабинета продавца. Выборки кабинета принимают
/// <c>sellerId</c> параметром, а не фильтруют после выборки: принадлежность продавцу проверяет
/// запрос, а не разметка.
/// </summary>
public interface IOrderQueries
{
    /// <summary>Все заказы одного оформления, в порядке создания — для страницы «заказ принят».</summary>
    Task<IReadOnlyList<Order>> ByCheckoutAsync(Guid reference, CancellationToken cancellationToken);

    /// <summary>Страница заказов продавца, опционально отфильтрованная по статусу.</summary>
    Task<Paged<Order>> ForSellerAsync(int sellerId, OrderStatus? status, int pageNumber, CancellationToken cancellationToken);

    /// <summary>Заказ продавца по идентификатору, либо <c>null</c>, если заказа нет или он чужой.</summary>
    Task<Order?> ForSellerByIdAsync(int sellerId, int orderId, CancellationToken cancellationToken);

    /// <summary>Страница заказов покупателя, свежие сверху — для истории заказов личного кабинета.</summary>
    Task<Paged<Order>> ForCustomerAsync(int customerId, int pageNumber, CancellationToken cancellationToken);

    /// <summary>Заказ покупателя по идентификатору, либо <c>null</c>, если заказа нет или он чужой.</summary>
    Task<Order?> ForCustomerByIdAsync(int customerId, int orderId, CancellationToken cancellationToken);
}
