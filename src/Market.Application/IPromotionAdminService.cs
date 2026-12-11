using Market.Domain;

namespace Market.Application;

/// <summary>
/// Ведение акций кабинетом продавца: список, карточка, товары внутри — только свои акции и
/// свои товары. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IPromotionAdminService
{
    /// <summary>Все акции продавца, включая выключенные и завершённые, недавние сверху.</summary>
    Task<IReadOnlyList<PromotionAdminItem>> ListAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Одна акция продавца с её товарами. <c>null</c>, если акции нет или она принадлежит
    /// другому продавцу — оба случая неразличимы для вызывающей стороны (404, не 403).
    /// </summary>
    Task<PromotionDetails?> GetAsync(string sellerUserId, int id, CancellationToken cancellationToken);

    /// <summary>Создаёт акцию текущего продавца.</summary>
    Task<PromotionOperationResult> CreateAsync(
        string sellerUserId, PromotionInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Правит условия акции — период и размер скидки.</summary>
    Task<PromotionOperationResult> UpdateAsync(
        string sellerUserId, int id, PromotionInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Включает акцию.</summary>
    Task<PromotionOperationResult> ActivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Выключает акцию.</summary>
    Task<PromotionOperationResult> DeactivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Добавляет товар в акцию — только свой товар продавца, чужой отклоняется
    /// понятной ошибкой, не 500-й.
    /// </summary>
    Task<PromotionOperationResult> AddProductAsync(
        string sellerUserId, int id, int productId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Убирает товар из акции.</summary>
    Task<PromotionOperationResult> RemoveProductAsync(
        string sellerUserId, int id, int promotionProductId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);
}

/// <summary>Строка списка акций кабинета.</summary>
public sealed record PromotionAdminItem(
    int Id, string Name, DateTime FromUtc, DateTime ToUtc, DiscountType DiscountType, long Value, bool IsActive,
    int ProductCount);

/// <summary>Акция с её товарами для карточки.</summary>
public sealed record PromotionDetails(
    int Id, string Name, DateTime FromUtc, DateTime ToUtc, DiscountType DiscountType, long Value, bool IsActive,
    IReadOnlyList<PromotionProductItem> Products);

/// <summary>Один товар в акции кабинета. <paramref name="HasVariants"/> — у товара есть варианты, и скидка на него не действует.</summary>
public sealed record PromotionProductItem(int Id, int ProductId, string ProductName, bool HasVariants);

/// <summary>Поля формы акции.</summary>
public sealed record PromotionInput(string Name, DateTime FromUtc, DateTime ToUtc, DiscountType DiscountType, long Value);

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record PromotionOperationResult(bool Succeeded, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public static PromotionOperationResult Success() => new(true, []);

    public static PromotionOperationResult CreatedResult(int id) => new(true, [], id);

    public static PromotionOperationResult Failure(string error) => new(false, [error]);

    public static PromotionOperationResult NotFound() => new(false, ["Акция не найдена."]);
}
