using Ailot.Domain;

namespace Ailot.Application;

/// <summary>
/// Полное ведение решений (товаров) площадки консолью владельца — через границу разработчиков:
/// список всех решений с фильтрами, паспорт, создание, правка, удаление и модерация. Отличается
/// от <see cref="IProductConsoleService"/> (витринный обзор и модерация без правки карточки) и от
/// <see cref="IProductAdminService"/> (кабинет: только свои товары и без смены владельца).
/// Реализация — в <c>Ailot.Infrastructure</c>.
/// </summary>
public interface IProductConsoleAdminService
{
    /// <summary>Страница решений всех разработчиков по фильтру.</summary>
    Task<ProductConsoleAdminPage> ListAsync(
        ProductConsoleAdminFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>
    /// Паспорт решения: карточка, состав (варианты, фотографии, характеристики), разработчик,
    /// состояния и показатели. <c>null</c>, если решения нет.
    /// </summary>
    Task<ProductConsoleAdminDetails?> GetAsync(int productId, CancellationToken cancellationToken);

    /// <summary>Решение для формы правки с токеном параллельного редактирования, либо <c>null</c>.</summary>
    Task<ProductConsoleAdminEdit?> GetForEditAsync(int productId, CancellationToken cancellationToken);

    /// <summary>Создаёт решение у выбранного активного разработчика.</summary>
    Task<ProductConsoleAdminResult> CreateAsync(
        ProductConsoleAdminInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Правит карточку решения. Смена разработчика и адреса — осознанные действия: адрес ломает
    /// внешние ссылки, перенос меняет владельца истории; вызывающая сторона предупреждает об этом.
    /// </summary>
    Task<ProductConsoleAdminResult> UpdateAsync(
        int productId, ProductConsoleAdminInput input, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет решение вместе с вариантами и фотографиями. Отказ, если решение фигурирует в
    /// заявках: история покупок не стирается, для таких случаев есть скрытие с витрины.
    /// </summary>
    Task<ProductConsoleAdminResult> DeleteAsync(
        int productId, string imagesRoot, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Скрывает решение с витрины решением владельца площадки. Причина обязательна.</summary>
    Task<ProductConsoleAdminResult> HideAsync(
        int productId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Снимает скрытие, наложенное владельцем площадки.</summary>
    Task<ProductConsoleAdminResult> UnhideAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Ставит отметку «Проверено площадкой».</summary>
    Task<ProductConsoleAdminResult> VerifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Снимает отметку «Проверено площадкой».</summary>
    Task<ProductConsoleAdminResult> UnverifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>
/// Фильтр списка «Решения» консоли. <see cref="Published"/> — публикация самим разработчиком
/// (<c>IsActive</c>), <see cref="HiddenByOwner"/> — снятие с витрины владельцем площадки,
/// <see cref="Verified"/> — отметка «Проверено площадкой».
/// </summary>
public sealed record ProductConsoleAdminFilter(
    string? Search, int? SellerId, int? CategoryId, bool? Published, bool? HiddenByOwner, bool? Verified);

/// <summary>Одна страница списка «Решения» — строки и общее число для пейджера.</summary>
public sealed record ProductConsoleAdminPage(IReadOnlyList<ProductConsoleAdminRow> Items, int TotalCount);

/// <summary>
/// Строка списка «Решения» консоли. <see cref="OrderCount"/> — число заявок, в которых решение
/// фигурирует; <see cref="RevenueKopecks"/> — сумма строк этих заявок.
/// </summary>
public sealed record ProductConsoleAdminRow(
    int Id, string Name, string Sku, string SellerName, int SellerId, string CategoryName, long PriceKopecks,
    bool Published, bool HiddenByOwner, bool VerifiedByOwner,
    int OrderCount, long RevenueKopecks, AvailabilityMode Availability, int? LeadTimeDays);

/// <summary>Вариант решения в паспорте консоли.</summary>
public sealed record ProductConsoleAdminVariant(string Code, string Name, long PriceKopecks, int StockQuantity);

/// <summary>Фотография решения в паспорте консоли — путь файла и размеры.</summary>
public sealed record ProductConsoleAdminImage(string FilePath, int Width, int Height, int DisplayOrder);

/// <summary>Заявка, в которой фигурирует решение, — для блока «Заявки» в паспорте.</summary>
public sealed record ProductConsoleAdminOrderRow(
    int OrderId, string Number, DateTime CreatedAtUtc, string CustomerName, long TotalKopecks,
    OrderStatus Status, int Quantity);

/// <summary>
/// Паспорт решения консоли: всё о карточке и её жизненном цикле одним снимком — состав,
/// разработчик, состояния, показатели и последние заявки.
/// </summary>
public sealed record ProductConsoleAdminDetails(
    int Id, string Slug, string Name, string Sku, string ShortDescription, string DescriptionHtml,
    long PriceKopecks, int StockQuantity, AvailabilityMode Availability, int? LeadTimeDays,
    bool Published, bool HiddenByOwner, string HiddenReason, bool VerifiedByOwner,
    string Manufacturer, string Industry, string Stack, string Maturity, string Limitations,
    int SellerId, string SellerName, string SellerSlug, int CategoryId, string CategoryName,
    int ImageCount, IReadOnlyList<ProductConsoleAdminVariant> Variants,
    IReadOnlyList<ProductConsoleAdminImage> Images, IReadOnlyList<ProductConsoleAdminOrderRow> Orders,
    long RevenueKopecks, int OrderCount, int ReviewCount, int QuestionCount);

/// <summary>Решение для формы правки — поля карточки и токен параллельного редактирования.</summary>
public sealed record ProductConsoleAdminEdit(
    int Id, string Slug, int SellerId, int CategoryId, string Name, string Sku, string ShortDescription,
    string DescriptionHtml, long PriceKopecks, int StockQuantity, bool IsActive, bool HiddenByOwner,
    string HiddenReason, bool VerifiedByOwner, string Manufacturer, AvailabilityMode Availability,
    int? LeadTimeDays, string Industry, string Stack, string Maturity, string Limitations, uint RowVersion);

/// <summary>
/// Поля формы решения. <see cref="Slug"/> и <see cref="Sku"/> пустые допустимы — адрес
/// вырабатывается из названия; смена <see cref="SellerId"/> переносит решение к другому
/// разработчику (владелец истории меняется — вызывающая сторона предупреждает).
/// </summary>
public sealed record ProductConsoleAdminInput(
    string Name, string Slug, int SellerId, int CategoryId, string Sku, string ShortDescription,
    string DescriptionHtml, long PriceKopecks, int StockQuantity, bool IsActive,
    AvailabilityMode Availability, int? LeadTimeDays, string Manufacturer,
    string Industry, string Stack, string Maturity, string Limitations);

/// <summary>Итог операции над решением консоли.</summary>
public enum ProductConsoleAdminOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>
/// Результат операции над решением. <see cref="Errors"/> — понятные человеку сообщения
/// (занятый адрес, решение в заявках и т. п.), не текст исключения.
/// </summary>
public sealed record ProductConsoleAdminResult(
    ProductConsoleAdminOutcome Outcome, int ProductId, IReadOnlyList<string> Errors)
{
    public static ProductConsoleAdminResult SuccessResult(int productId) =>
        new(ProductConsoleAdminOutcome.Success, productId, []);

    public static ProductConsoleAdminResult NotFound() => new(ProductConsoleAdminOutcome.NotFound, 0, []);

    public static ProductConsoleAdminResult Failure(string error) =>
        new(ProductConsoleAdminOutcome.ValidationFailed, 0, [error]);

    public static ProductConsoleAdminResult ConflictResult() =>
        new(ProductConsoleAdminOutcome.Conflict, 0, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
