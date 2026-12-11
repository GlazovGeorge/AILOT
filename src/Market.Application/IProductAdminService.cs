using Market.Domain;

namespace Market.Application;

/// <summary>
/// Ведение товаров кабинетом продавца: список, создание, правка, удаление — только своих товаров.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IProductAdminService
{
    /// <summary>Страница товаров продавца — идентификатор берётся из учётной записи, не аргументом.</summary>
    Task<Paged<ProductAdminItem>> ListAsync(
        string sellerUserId, string? search, int page, CancellationToken cancellationToken);

    /// <summary>
    /// Товар для формы правки. <c>null</c>, если товара нет или он принадлежит другому продавцу —
    /// оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<ProductEditItem?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken);

    /// <summary>Категории для выбора в форме — создать новую отсюда нельзя.</summary>
    Task<IReadOnlyList<CategoryOption>> ListCategoryOptionsAsync(CancellationToken cancellationToken);

    /// <summary>Создаёт товар текущего продавца.</summary>
    Task<ProductOperationResult> CreateAsync(
        string sellerUserId, ProductInput input, CancellationToken cancellationToken);

    /// <summary>
    /// Правит товар. <see cref="ProductOperationOutcome.NotFound"/> — товара нет или он чужой.
    /// <paramref name="rowVersion"/> — токен параллельного редактирования, снятый при открытии
    /// формы: если запись изменена другим пользователем с тех пор, обновление отклоняется
    /// (<see cref="ProductOperationOutcome.Conflict"/>), а не перезаписывает её молча.
    /// </summary>
    Task<ProductOperationResult> UpdateAsync(
        string sellerUserId, int productId, ProductInput input, uint rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Сохраняет SEO-поля товара (вкладка «SEO» кабинета) — только своего товара, с тем же
    /// токеном параллельного редактирования, что <see cref="UpdateAsync"/>.
    /// </summary>
    Task<ProductOperationResult> UpdateSeoAsync(
        string sellerUserId, int productId, SeoInput seo, uint rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет товар вместе с его вариантами и фотографиями — строки в БД каскадом (DATABASE.md),
    /// файлы фотографий на диске (в <paramref name="imagesRoot"/>) явно, тем же приёмом, что
    /// <see cref="IProductImageAdminService.DeleteAsync"/>.
    /// </summary>
    Task<ProductOperationResult> DeleteAsync(
        string sellerUserId, int productId, string imagesRoot, CancellationToken cancellationToken);
}

/// <summary>Строка списка товаров кабинета.</summary>
public sealed record ProductAdminItem(
    int Id, string Name, string Sku, long PriceKopecks, int StockQuantity, bool IsActive, int ImageCount,
    bool HiddenByOwner, AvailabilityMode Availability = AvailabilityMode.InStock, int? LeadTimeDays = null);

/// <summary>
/// Товар для формы правки. <see cref="RowVersion"/> — токен параллельного редактирования
/// (значение системного столбца PostgreSQL <c>xmin</c> на момент чтения), несётся формой карточки
/// и возвращается в <see cref="IProductAdminService.UpdateAsync"/>. <see cref="HiddenByOwner"/>/
/// <see cref="HiddenReason"/> — read-only для продавца, меняет только консоль владельца.
/// </summary>
public sealed record ProductEditItem(
    int Id, string Slug, int CategoryId, string Name, string Sku, string ShortDescription,
    string DescriptionHtml, long PriceKopecks, int StockQuantity, bool IsActive, uint RowVersion,
    bool HiddenByOwner, string HiddenReason, string SellerName, string SeoTitle, string SeoH1, string SeoDescription,
    AvailabilityMode Availability = AvailabilityMode.InStock, int? LeadTimeDays = null, string Manufacturer = "");

/// <summary>Категория в списке выбора формы товара.</summary>
public sealed record CategoryOption(int Id, string Name);

/// <summary>Поля формы товара. <see cref="Slug"/> пустой — адрес вырабатывается из названия.</summary>
public sealed record ProductInput(
    string Name, string Sku, string Slug, int CategoryId, string ShortDescription,
    string DescriptionHtml, long PriceKopecks, int StockQuantity, bool IsActive,
    AvailabilityMode Availability = AvailabilityMode.InStock, int? LeadTimeDays = null, string Manufacturer = "");

/// <summary>Итог операции над товаром.</summary>
public enum ProductOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>
/// Результат операции над товаром. <see cref="Errors"/> — понятные пользователю сообщения
/// (занятый адрес, категория не найдена и т. п.), не текст исключения. <see cref="ProductOperationOutcome.Conflict"/> —
/// отдельно от прочих ошибок: запись изменена другим пользователем между открытием формы
/// и сохранением, ввод не потерян, повторное сохранение — осознанное действие пользователя.
/// </summary>
public sealed record ProductOperationResult(ProductOperationOutcome Outcome, int ProductId, IReadOnlyList<string> Errors)
{
    public static ProductOperationResult Success(int productId) => new(ProductOperationOutcome.Success, productId, []);

    public static ProductOperationResult NotFound() => new(ProductOperationOutcome.NotFound, 0, []);

    public static ProductOperationResult Failure(string error) =>
        new(ProductOperationOutcome.ValidationFailed, 0, [error]);

    public static ProductOperationResult ConflictResult() =>
        new(ProductOperationOutcome.Conflict, 0, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
