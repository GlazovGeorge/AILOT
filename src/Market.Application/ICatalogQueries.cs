using Market.Domain;

namespace Market.Application;

/// <summary>
/// Чтение каталога для витрины: только активные товары активных продавцов, постранично.
/// Реализация — в <c>Market.Infrastructure</c>; страницы обращаются сюда, не к <c>DbContext</c>
/// напрямую.
/// </summary>
public interface ICatalogQueries
{
    /// <summary>Все активные категории, отсортированные по порядку показа.</summary>
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken);

    /// <summary>Страница активных товаров всего каталога. Страница вне диапазона — пустой список.</summary>
    Task<Paged<Product>> GetCatalogAsync(int page, CancellationToken cancellationToken);

    /// <summary>
    /// Категория по slug вместе со страницей её активных товаров, либо <c>null</c>,
    /// если такой категории нет.
    /// </summary>
    Task<(Category Category, Paged<Product> Products)?> GetCategoryAsync(
        string categorySlug, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Активный товар по slug со всем нужным карточке (продавец, категория, варианты, фото),
    /// либо <c>null</c>, если такого товара нет, он неактивен или неактивен его продавец.
    /// </summary>
    Task<Product?> GetProductAsync(string productSlug, CancellationToken cancellationToken);

    /// <summary>
    /// Ищет активные товары активных продавцов по названию, артикулу и краткому описанию —
    /// без учёта регистра. Пустая строка не вызывается: пустой запрос обрабатывает страница.
    /// </summary>
    Task<Paged<Product>> SearchAsync(string query, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Срез витрины по фильтрам и порядку: категория, продавец, цена, только доступные,
    /// текст. Пустой запрос — весь каталог по названию; страница вне диапазона — пустой список.
    /// </summary>
    Task<Paged<Product>> QueryAsync(CatalogQuery query, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Фасеты среза для панели фильтров: сколько найдено по всем условиям; продавцы, границы
    /// цены и характеристики — по срезу без фильтра по продавцу, цене и характеристикам (что
    /// ещё можно выбрать). Характеристики считаются только при заданной категории.
    /// </summary>
    Task<CatalogFacets> GetFacetsAsync(CatalogQuery query, CancellationToken cancellationToken);

    /// <summary>Число активных товаров и небольшая подборка из них — для главной страницы.</summary>
    Task<(int ProductCount, IReadOnlyList<Product> Sample)> GetHomeSampleAsync(
        int sampleSize, CancellationToken cancellationToken);

    /// <summary>
    /// Число активных товаров активных продавцов по категориям (ключ — идентификатор категории) —
    /// для плиток главной. Категория без товаров в словаре отсутствует.
    /// </summary>
    Task<IReadOnlyDictionary<int, int>> GetCategoryProductCountsAsync(CancellationToken cancellationToken);

    /// <summary>Все активные товары одним списком, без разбивки на страницы — для карты сайта.</summary>
    Task<IReadOnlyList<string>> GetActiveProductSlugsAsync(CancellationToken cancellationToken);

    /// <summary>Число разных продавцов с активными товарами в категории — для заголовка страницы (SEO.md).</summary>
    Task<int> GetCategorySellerCountAsync(int categoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Включённые акции продавцов по каждому из товаров, одним запросом на весь список —
    /// вызывающая сторона решает, действуют ли они прямо сейчас (<see cref="Product.PriceAt"/>),
    /// запрос отдаёт кандидатов без фильтра по периоду, чтобы не дублировать это правило в каждом
    /// месте показа цены. Товар без акций в словаре отсутствует.
    /// </summary>
    Task<IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>>> GetPromotionsForProductsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken);

    /// <summary>
    /// Какие из товаров имеют варианты — для списков витрины, которые варианты не загружают:
    /// акция действует только на цену товара без вариантов, и список обязан показывать ту же
    /// цену, что карточка.
    /// </summary>
    Task<IReadOnlySet<int>> GetProductIdsWithVariantsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken);
}
