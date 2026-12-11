namespace Market.Application;

/// <summary>
/// Параметры (характеристики) товара в кабинете продавца: список, добавление, правка значения,
/// удаление, порядок — только своего товара, как и <see cref="IProductVariantAdminService"/>.
/// Характеристика выбирается из активных значений словаря <c>characteristics</c>, значение —
/// свободный текст продавца. Всё — через доменные методы агрегата (<c>Product.AddParameter</c>/
/// <c>RemoveParameter</c>/<c>MoveParameterUp</c>/<c>MoveParameterDown</c>). Реализация — в
/// <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductParameterAdminService
{
    /// <summary>
    /// Товар с его параметрами и списком характеристик, доступных для выбора (активные, ещё не
    /// занятые этим товаром). <c>null</c>, если товара нет или он принадлежит другому продавцу —
    /// оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<ProductParametersView?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken);

    /// <summary>Добавляет параметр. Повтор той же характеристики у товара — понятная ошибка формы.</summary>
    Task<ProductParameterOperationResult> CreateAsync(
        string sellerUserId, int productId, int characteristicId, string value, CancellationToken cancellationToken);

    /// <summary>
    /// Правит значение параметра. <paramref name="rowVersion"/> — токен параллельного
    /// редактирования, снятый при открытии формы: запись изменена между чтением и сохранением —
    /// отклонено, не перезаписано молча.
    /// </summary>
    Task<ProductParameterOperationResult> UpdateAsync(
        string sellerUserId, int productId, int parameterId, string value, uint rowVersion,
        CancellationToken cancellationToken);

    /// <summary>Удаляет параметр.</summary>
    Task<ProductParameterOperationResult> DeleteAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа с предыдущим по порядку параметром.</summary>
    Task<ProductParameterOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа со следующим по порядку параметром.</summary>
    Task<ProductParameterOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int parameterId, CancellationToken cancellationToken);
}

/// <summary>Товар, его параметры и характеристики, доступные для добавления.</summary>
public sealed record ProductParametersView(
    int ProductId, string ProductName, IReadOnlyList<ProductParameterItem> Parameters,
    IReadOnlyList<CharacteristicOption> AvailableCharacteristics);

/// <summary>Один параметр в списке.</summary>
public sealed record ProductParameterItem(
    int Id, int CharacteristicId, string CharacteristicName, string Value, uint RowVersion);

/// <summary>Характеристика, доступная для выбора в форме добавления параметра.</summary>
public sealed record CharacteristicOption(int Id, string Name);

/// <summary>Итог операции над параметром.</summary>
public enum ProductParameterOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.</summary>
public sealed record ProductParameterOperationResult(ProductParameterOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductParameterOperationResult Success() => new(ProductParameterOutcome.Success, []);

    public static ProductParameterOperationResult NotFound() => new(ProductParameterOutcome.NotFound, []);

    public static ProductParameterOperationResult Failure(string error) =>
        new(ProductParameterOutcome.ValidationFailed, [error]);

    public static ProductParameterOperationResult ConflictResult() => new(
        ProductParameterOutcome.Conflict,
        ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
