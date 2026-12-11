using Market.Domain;

namespace Market.Application;

/// <summary>Чтение продавцов для витрины: только активные. Реализация — в Market.Infrastructure.</summary>
public interface ISellerQueries
{
    /// <summary>Активные продавцы с числом их активных товаров, по имени.</summary>
    Task<IReadOnlyList<SellerSummary>> GetActiveSellersAsync(CancellationToken cancellationToken);

    /// <summary>Число активных продавцов — для главной страницы, без загрузки всего списка.</summary>
    Task<int> GetActiveSellerCountAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Активный продавец по slug вместе со страницей его активных товаров, либо <c>null</c>,
    /// если такого продавца нет или он неактивен.
    /// </summary>
    Task<(Seller Seller, Paged<Product> Products)?> GetSellerAsync(
        string sellerSlug, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Продавцы по идентификаторам, независимо от состояния — для страниц, которым нужен продавец
    /// заказа, а не витрины (страница «заказ принят»: продавец мог быть заблокирован уже после
    /// оформления, но условия оплаты и доставки в заказе всё равно нужно показать).
    /// </summary>
    Task<IReadOnlyDictionary<int, Seller>> GetByIdsAsync(IReadOnlyList<int> sellerIds, CancellationToken cancellationToken);
}
