using Market.Domain;

namespace Market.Application;

/// <summary>
/// Рассмотрение заявок продавцов и ведение продавцов консолью владельца: одобрение, отклонение,
/// список всех состояний, карточка, блокировка и разблокировка. Реализация —
/// в <c>Market.Infrastructure</c>. Отправку письма о решении делает вызывающая сторона (Web) —
/// тем же приёмом, что подтверждение почты при регистрации.
/// </summary>
public interface ISellerAdminService
{
    /// <summary>Заявки, ожидающие решения — только с подтверждённой почтой.</summary>
    Task<IReadOnlyList<SellerApplicationItem>> ListPendingAsync(CancellationToken cancellationToken);

    /// <summary>Уже одобренные продавцы — площадка целиком.</summary>
    Task<IReadOnlyList<SellerApplicationItem>> ListApprovedAsync(CancellationToken cancellationToken);

    /// <summary>Одобряет заявку: <c>Pending → Active</c>.</summary>
    Task<SellerDecisionResult> ApproveAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Отклоняет заявку: <c>Pending → Rejected</c>.</summary>
    Task<SellerDecisionResult> RejectAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Все продавцы, во всех состояниях, с числом товаров и заказов — для списка консоли.</summary>
    Task<IReadOnlyList<SellerConsoleItem>> ListAllAsync(CancellationToken cancellationToken);

    /// <summary>Один продавец для карточки консоли, либо <c>null</c>, если не найден.</summary>
    Task<SellerConsoleDetails?> GetDetailsAsync(int sellerId, CancellationToken cancellationToken);

    /// <summary>
    /// Блокирует продавца: <c>Active → Blocked</c>. Причина обязательна — идёт в аудит и в письмо
    /// продавцу, на профиле не сохраняется.
    /// </summary>
    Task<SellerDecisionResult> BlockAsync(
        int sellerId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Возвращает продавца из блокировки: <c>Blocked → Active</c>. Причина необязательна.</summary>
    Task<SellerDecisionResult> UnblockAsync(
        int sellerId, string? reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Строка списка «Продавцы» консоли — все состояния, со счётчиками.</summary>
public sealed record SellerConsoleItem(
    int Id, string Name, string Email, SellerState State, int ProductCount, int OrderCount, DateTime CreatedAtUtc);

/// <summary>Карточка продавца в консоли — профиль (read-only) и счётчики.</summary>
public sealed record SellerConsoleDetails(
    int Id, string Slug, string Name, string Email, string Description, string PaymentTerms, string DeliveryTerms,
    SellerState State, int ProductCount, int OrderCount, DateTime CreatedAtUtc);

/// <summary>Строка списка заявок/продавцов консоли.</summary>
public sealed record SellerApplicationItem(
    int Id, string Name, string Email, string Description, DateTime CreatedAtUtc);

/// <summary>
/// Результат решения по заявке. <see cref="NotifyEmail"/> — адрес для письма о решении, если у
/// продавца есть связанная учётная запись (пусто у заведённых без неё — импорт, тестовый набор:
/// слать некому). <see cref="Errors"/> — понятные пользователю сообщения, не текст исключения.
/// </summary>
public sealed record SellerDecisionResult(bool Succeeded, string? NotifyEmail, IReadOnlyList<string> Errors)
{
    public static SellerDecisionResult Success(string? notifyEmail) => new(true, notifyEmail, []);

    public static SellerDecisionResult Failure(string error) => new(false, null, [error]);
}
