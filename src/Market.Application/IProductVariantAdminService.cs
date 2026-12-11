namespace Market.Application;

/// <summary>
/// Варианты товара в кабинете продавца: список, добавление, правка, удаление — только своего
/// товара, как и <see cref="IProductAdminService"/>. Всё — через доменные методы агрегата
/// (<c>Product.AddVariant</c>/<c>UpdateDetails</c>/<c>RemoveVariant</c>), без прямых операций
/// над таблицей вариантов. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductVariantAdminService
{
    /// <summary>
    /// Товар с его вариантами. <c>null</c>, если товара нет или он принадлежит другому
    /// продавцу — оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<ProductVariantsView?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken);

    /// <summary>Добавляет вариант. Код уже занят в пределах товара — понятная ошибка формы.</summary>
    Task<ProductVariantOperationResult> CreateAsync(
        string sellerUserId, int productId, VariantInput input, CancellationToken cancellationToken);

    /// <summary>
    /// Правит название, цену и остаток варианта. Код не меняет — у домена нет метода смены кода,
    /// он неизменен с момента создания.
    /// </summary>
    Task<ProductVariantOperationResult> UpdateAsync(
        string sellerUserId, int productId, int variantId, VariantUpdateInput input,
        CancellationToken cancellationToken);

    /// <summary>Удаляет вариант.</summary>
    Task<ProductVariantOperationResult> DeleteAsync(
        string sellerUserId, int productId, int variantId, CancellationToken cancellationToken);
}

/// <summary>Товар и его варианты для страницы кабинета.</summary>
public sealed record ProductVariantsView(int ProductId, string ProductName, IReadOnlyList<ProductVariantItem> Variants);

/// <summary>Один вариант в списке.</summary>
public sealed record ProductVariantItem(int Id, string Code, string Name, long PriceKopecks, int StockQuantity);

/// <summary>Поля формы добавления варианта.</summary>
public sealed record VariantInput(string Code, string Name, long PriceKopecks, int StockQuantity);

/// <summary>Поля формы правки варианта — без кода (см. <see cref="IProductVariantAdminService.UpdateAsync"/>).</summary>
public sealed record VariantUpdateInput(string Name, long PriceKopecks, int StockQuantity);

/// <summary>Итог операции над вариантом.</summary>
public enum ProductVariantOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.
/// </summary>
public sealed record ProductVariantOperationResult(ProductVariantOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductVariantOperationResult Success() => new(ProductVariantOutcome.Success, []);

    public static ProductVariantOperationResult NotFound() => new(ProductVariantOutcome.NotFound, []);

    public static ProductVariantOperationResult Failure(string error) =>
        new(ProductVariantOutcome.ValidationFailed, [error]);
}
