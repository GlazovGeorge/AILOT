using Market.Domain;

namespace Market.Application;

/// <summary>
/// Ведение промокодов кабинетом продавца — только свои коды. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IPromoCodeAdminService
{
    /// <summary>Все коды продавца, включая выключенные и завершённые, недавние сверху.</summary>
    Task<IReadOnlyList<PromoCodeAdminItem>> ListAsync(string sellerUserId, CancellationToken cancellationToken);

    /// <summary>Один код продавца; <c>null</c>, если кода нет или он чужой (оба случая неразличимы — 404).</summary>
    Task<PromoCodeAdminItem?> GetAsync(string sellerUserId, int id, CancellationToken cancellationToken);

    /// <summary>Создаёт код текущего продавца; повтор слова у того же продавца отклоняется.</summary>
    Task<PromoCodeOperationResult> CreateAsync(
        string sellerUserId, PromoCodeInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Правит условия кода — слово не меняется (оно уже могло разойтись по покупателям).</summary>
    Task<PromoCodeOperationResult> UpdateAsync(
        string sellerUserId, int id, PromoCodeInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Включает код.</summary>
    Task<PromoCodeOperationResult> ActivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Выключает код.</summary>
    Task<PromoCodeOperationResult> DeactivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Чтение промокодов оформлением заказа.</summary>
public interface IPromoCodeQueries
{
    /// <summary>
    /// Коды по слову, действующие прямо сейчас, — по одному на продавца (слово уникально в пределах
    /// продавца, у разных продавцов может совпадать). Пустой список — кода нет или он недействителен.
    /// </summary>
    Task<IReadOnlyList<PromoCode>> FindApplicableAsync(string code, DateTime nowUtc, CancellationToken cancellationToken);
}

/// <summary>Строка списка и карточка промокода кабинета.</summary>
public sealed record PromoCodeAdminItem(
    int Id, string Code, DateTime FromUtc, DateTime ToUtc, DiscountType DiscountType, long Value, int MaxUses,
    int Uses, bool IsActive, string Comment);

/// <summary>Поля формы промокода. <see cref="Code"/> читается только при создании.</summary>
public sealed record PromoCodeInput(
    string? Code, DateTime FromUtc, DateTime ToUtc, DiscountType DiscountType, long Value, int MaxUses, string? Comment);

/// <summary>Результат операции. <see cref="Errors"/> — понятные пользователю сообщения.</summary>
public sealed record PromoCodeOperationResult(bool Succeeded, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public static PromoCodeOperationResult Success() => new(true, []);

    public static PromoCodeOperationResult CreatedResult(int id) => new(true, [], id);

    public static PromoCodeOperationResult Failure(string error) => new(false, [error]);

    public static PromoCodeOperationResult NotFound() => new(false, ["Промокод не найден."]);
}
