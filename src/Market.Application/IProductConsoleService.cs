namespace Market.Application;

/// <summary>
/// Обзор товаров площадки для консоли владельца и модерация видимости. Консоль не редактирует
/// чужой товар (карточку, фото, варианты — это кабинет продавца, <see cref="IProductAdminService"/>),
/// только видит его и может снять с витрины отдельно от воли продавца. Реализация —
/// в <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductConsoleService
{
    /// <summary>Страница товаров всех продавцов по фильтру.</summary>
    Task<ProductConsolePage> ListAsync(
        ProductConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Товар для просмотра (read-only), либо <c>null</c>, если такого товара нет.</summary>
    Task<ProductConsoleDetails?> GetAsync(int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Скрывает товар с витрины решением владельца площадки. Причина обязательна — видна
    /// продавцу в кабинете.
    /// </summary>
    Task<ProductConsoleOperationResult> HideAsync(
        int productId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Возвращает товар на витрину — снимает скрытие, наложенное владельцем площадки.</summary>
    Task<ProductConsoleOperationResult> UnhideAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Ставит отметку «Проверено площадкой» — доверительный маркер, не модерация.</summary>
    Task<ProductConsoleOperationResult> VerifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Снимает отметку «Проверено площадкой».</summary>
    Task<ProductConsoleOperationResult> UnverifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Фильтр списка товаров консоли. Пустое/<c>null</c>-поле — фильтр не применяется.</summary>
public sealed record ProductConsoleFilter(string? Search, int? SellerId, int? CategoryId, bool? IsActive, bool? HiddenByOwner);

/// <summary>Одна страница списка товаров консоли.</summary>
public sealed record ProductConsolePage(IReadOnlyList<ProductConsoleItem> Items, int TotalCount);

/// <summary>Строка списка «Товары» консоли.</summary>
public sealed record ProductConsoleItem(
    int Id, string Name, string SellerName, string CategoryName, int VariantCount, long PriceFromKopecks,
    bool IsActive, bool HiddenByOwner);

/// <summary>Строка состава для просмотра — то же, что видит продавец в форме, без полей формы.</summary>
public sealed record ProductConsoleVariant(string Code, string Name, long PriceKopecks, int StockQuantity);

/// <summary>Карточка товара для просмотра консолью — read-only, без формы правки.</summary>
public sealed record ProductConsoleDetails(
    int Id, string Slug, string Name, string Sku, string ShortDescription, string DescriptionHtml,
    long PriceKopecks, int StockQuantity, bool IsActive, int SellerId, string SellerName, string SellerSlug,
    int CategoryId, string CategoryName, bool HiddenByOwner, string HiddenReason,
    IReadOnlyList<ProductConsoleVariant> Variants, int ImageCount,
    string Manufacturer = "", bool VerifiedByOwner = false);

/// <summary>Итог скрытия/показа товара консолью.</summary>
public enum ProductConsoleOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятное пользователю сообщение (пустая причина
/// скрытия), не текст исключения.
/// </summary>
public sealed record ProductConsoleOperationResult(ProductConsoleOperationOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductConsoleOperationResult Success() => new(ProductConsoleOperationOutcome.Success, []);

    public static ProductConsoleOperationResult NotFound() => new(ProductConsoleOperationOutcome.NotFound, []);

    public static ProductConsoleOperationResult Failure(string error) =>
        new(ProductConsoleOperationOutcome.ValidationFailed, [error]);
}
