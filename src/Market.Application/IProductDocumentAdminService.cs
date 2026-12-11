namespace Market.Application;

/// <summary>
/// Документы товара (инструкция, паспорт, сертификат) в кабинете продавца: список, загрузка,
/// порядок, удаление — только своего товара, тем же приёмом, что <see cref="IProductImageAdminService"/>.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductDocumentAdminService
{
    /// <summary>
    /// Товар с его документами. <c>null</c>, если товара нет или он принадлежит другому
    /// продавцу — оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<ProductDocumentsView?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Загружает один документ. Только PDF (проверка по сигнатуре файла <c>%PDF-</c>, не по
    /// расширению) и не больше <c>imageProcessingOptions.MaxUploadBytes</c>.
    /// </summary>
    Task<ProductDocumentOperationResult> UploadAsync(
        string sellerUserId, int productId, string title, byte[] content, string imagesRoot,
        CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа с предыдущим документом.</summary>
    Task<ProductDocumentOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int documentId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа со следующим документом.</summary>
    Task<ProductDocumentOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int documentId, CancellationToken cancellationToken);

    /// <summary>Удаляет документ — и файл с диска (в <paramref name="imagesRoot"/>), и строку в БД.</summary>
    Task<ProductDocumentOperationResult> DeleteAsync(
        string sellerUserId, int productId, int documentId, string imagesRoot, CancellationToken cancellationToken);
}

/// <summary>Товар и его документы для страницы кабинета.</summary>
public sealed record ProductDocumentsView(int ProductId, string ProductName, IReadOnlyList<ProductDocumentItem> Documents);

/// <summary>Один документ в списке.</summary>
public sealed record ProductDocumentItem(int Id, string Title, string FilePath, long SizeBytes, int DisplayOrder);

/// <summary>Итог операции над документом.</summary>
public enum ProductDocumentOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.
/// </summary>
public sealed record ProductDocumentOperationResult(ProductDocumentOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductDocumentOperationResult Success() => new(ProductDocumentOutcome.Success, []);

    public static ProductDocumentOperationResult NotFound() => new(ProductDocumentOutcome.NotFound, []);

    public static ProductDocumentOperationResult Failure(string error) =>
        new(ProductDocumentOutcome.ValidationFailed, [error]);
}
