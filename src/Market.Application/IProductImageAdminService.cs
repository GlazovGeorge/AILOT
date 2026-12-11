namespace Market.Application;

/// <summary>
/// Фотографии товара в кабинете продавца: список, загрузка, порядок, удаление — только своего
/// товара, как и <see cref="IProductAdminService"/>. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductImageAdminService
{
    /// <summary>
    /// Товар с его фотографиями. <c>null</c>, если товара нет или он принадлежит другому
    /// продавцу — оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<ProductImagesView?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken);

    /// <summary>
    /// Загружает одну или несколько фотографий — обрабатывает и сохраняет всё вместе или ничего:
    /// один нераспознанный файл, превышение размера или числа фотографий отклоняет всю пачку
    /// понятной ошибкой, не полдела молча. <paramref name="imagesRoot"/> — каталог изображений;
    /// у Infrastructure нет своего мнения, где он лежит, это знает только вызывающая сторона.
    /// </summary>
    Task<ProductImageOperationResult> UploadAsync(
        string sellerUserId, int productId, IReadOnlyList<UploadedImageContent> files, string imagesRoot,
        CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа с предыдущей фотографией.</summary>
    Task<ProductImageOperationResult> MoveUpAsync(
        string sellerUserId, int productId, int imageId, CancellationToken cancellationToken);

    /// <summary>Меняет местами порядок показа со следующей фотографией.</summary>
    Task<ProductImageOperationResult> MoveDownAsync(
        string sellerUserId, int productId, int imageId, CancellationToken cancellationToken);

    /// <summary>Удаляет фотографию — и файлы с диска (в <paramref name="imagesRoot"/>), и строку в БД.</summary>
    Task<ProductImageOperationResult> DeleteAsync(
        string sellerUserId, int productId, int imageId, string imagesRoot, CancellationToken cancellationToken);
}

/// <summary>Товар и его фотографии для страницы кабинета.</summary>
public sealed record ProductImagesView(int ProductId, string ProductName, IReadOnlyList<ProductImageItem> Images);

/// <summary>Одна фотография в списке.</summary>
public sealed record ProductImageItem(int Id, string FilePath, int Width, int Height, int DisplayOrder);

/// <summary>Содержимое одного загружаемого файла — имя только для текста ошибки.</summary>
public sealed record UploadedImageContent(string FileName, byte[] Content);

/// <summary>Итог операции над фотографией/пачкой фотографий.</summary>
public enum ProductImageOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.
/// </summary>
public sealed record ProductImageOperationResult(ProductImageOutcome Outcome, IReadOnlyList<string> Errors)
{
    public static ProductImageOperationResult Success() => new(ProductImageOutcome.Success, []);

    public static ProductImageOperationResult NotFound() => new(ProductImageOutcome.NotFound, []);

    public static ProductImageOperationResult Failure(string error) =>
        new(ProductImageOutcome.ValidationFailed, [error]);

    public static ProductImageOperationResult Failure(IReadOnlyList<string> errors) =>
        new(ProductImageOutcome.ValidationFailed, errors);
}
