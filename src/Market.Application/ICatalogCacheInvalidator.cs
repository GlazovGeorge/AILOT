namespace Market.Application;

/// <summary>
/// Точечный сброс кэша публичных страниц витрины после правки из консоли или кабинета — по
/// затронутым сущностям, не кэш целиком (иначе смысл кэша обнуляется при массовом вводе товаров).
/// Реализация — в <c>Market.Web</c>, единственном месте, где доступен <c>IOutputCacheStore</c>
/// (направление зависимостей — Application не знает о деталях ASP.NET Core output caching).
/// Неудача сброса не бросает исключение вызывающей стороне — она пишет предупреждение в лог
/// и не мешает уже совершённому сохранению.
/// </summary>
public interface ICatalogCacheInvalidator
{
    /// <summary>
    /// Правка товара (карточка, фотографии, варианты) — сбрасывает страницу товара, страницу его
    /// категории (или категорий, если товар только что переехал в другую) и страницу его продавца.
    /// </summary>
    Task InvalidateProductAsync(
        string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
        CancellationToken cancellationToken);

    /// <summary>Правка категории — сбрасывает её страницу и главную.</summary>
    Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken);

    /// <summary>Правка профиля продавца — сбрасывает его страницу и список продавцов.</summary>
    Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken);

    /// <summary>
    /// Смена состояния продавца консолью владельца (одобрение, блокировка) — затрагивает его
    /// страницу, страницы всех его товаров, категории этих товаров и общие списки (каталог, главная).
    /// </summary>
    Task InvalidateSellerStateAsync(
        string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
        CancellationToken cancellationToken);

    /// <summary>
    /// Полный сброс кэша витрины — только для изменений, затрагивающих каждую страницу разом
    /// (бренд площадки в шапке/подвале). Точечных тегов для этого недостаточно: перечислять все
    /// продукты/категории/продавцов ради одной строки в шапке дороже, чем сбросить кэш целиком —
    /// такая правка редка (смена бренда), это осознанный компромисс, не default для всего подряд.
    /// </summary>
    Task InvalidateSiteAsync(CancellationToken cancellationToken);

    /// <summary>Правка информационной страницы — сбрасывает её страницу на витрине.</summary>
    Task InvalidatePageAsync(string pageSlug, CancellationToken cancellationToken);

    /// <summary>Правка баннера или подборки — сбрасывает только главную страницу.</summary>
    Task InvalidateHomeAsync(CancellationToken cancellationToken);
}
