using Ailot.Domain;

namespace Ailot.Application;

/// <summary>
/// Рассмотрение заявок продавцов и ведение продавцов консолью владельца: одобрение, отклонение,
/// список всех состояний, карточка, блокировка и разблокировка. Реализация —
/// в <c>Ailot.Infrastructure</c>. Отправку письма о решении делает вызывающая сторона (Web) —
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

    /// <summary>
    /// Страница раздела «Разработчики» консоли: поиск по названию и почте, фильтры состояния и
    /// проверки, сортировка, постраничная разбивка. Счётчики решений и заявок — по всей площадке.
    /// </summary>
    Task<SellerConsolePage> ListPageAsync(
        SellerConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Один продавец для карточки консоли, либо <c>null</c>, если не найден.</summary>
    Task<SellerConsoleDetails?> GetDetailsAsync(int sellerId, CancellationToken cancellationToken);

    /// <summary>
    /// Карточка разработчика одним запросом: профиль, состояние проверки, счётчики, решения и
    /// последние заявки — всё, что консоли нужно показать про него на одном экране.
    /// </summary>
    Task<SellerConsoleProfile?> GetProfileAsync(int sellerId, CancellationToken cancellationToken);

    /// <summary>
    /// Блокирует продавца: <c>Active → Blocked</c>. Причина обязательна — идёт в аудит и в письмо
    /// продавцу, на профиле не сохраняется.
    /// </summary>
    Task<SellerDecisionResult> BlockAsync(
        int sellerId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>Возвращает продавца из блокировки: <c>Blocked → Active</c>. Причина необязательна.</summary>
    Task<SellerDecisionResult> UnblockAsync(
        int sellerId, string? reason, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Ставит или снимает отметку «проверен площадкой» — доверительный маркер, не состояние
    /// регистрации. Витрина показывает его на странице исполнителя, поэтому кэш сбрасывается
    /// тем же путём, что при смене состояния.
    /// </summary>
    Task<SellerVerificationResult> SetVerifiedAsync(
        int sellerId, bool verified, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Заводит разработчика вручную, вместе с учётной записью: Identity-пользователь, роль
    /// <c>Seller</c>, подтверждённая почта. Новый разработчик сразу активен — консоль не заводит
    /// заявки, которые ей же и рассматривать.
    /// </summary>
    Task<SellerConsoleOperationResult> CreateAsync(
        SellerCreateInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Правит профиль разработчика (название, описание, отрасли, стек, условия). <paramref name="rowVersion"/> —
    /// токен параллельного редактирования, снятый при открытии формы: изменённая запись — конфликт.
    /// </summary>
    Task<SellerConsoleOperationResult> UpdateAsync(
        int sellerId, SellerUpdateInput input, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет разработчика насовсем, вместе с его учётной записью. Отказ, если у него остались
    /// решения или заявки: история площадки не стирается, для таких случаев есть блокировка.
    /// </summary>
    Task<SellerConsoleOperationResult> DeleteAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken);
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
/// Фильтр списка «Разработчики» консоли. Пустое/<c>null</c>-поле — фильтр не применяется.
/// <see cref="Verified"/> — проверен ли исполнитель по открытым данным.
/// </summary>
public sealed record SellerConsoleFilter(string? Search, SellerState? State, bool? Verified);

/// <summary>Одна страница списка «Разработчики» — строки и общее число для пейджера.</summary>
public sealed record SellerConsolePage(IReadOnlyList<SellerConsoleRow> Items, int TotalCount);

/// <summary>Строка списка «Разработчики» консоли.</summary>
public sealed record SellerConsoleRow(
    int Id, string Name, string Email, SellerState State, bool Verified,
    int ProductCount, int OrderCount, DateTime CreatedAtUtc);

/// <summary>
/// Решение в составе карточки разработчика — что продает и в каком состоянии карточка.
/// <see cref="PriceKopecks"/> — цена товара без вариантов (цена «от» в списке решений
/// считается отдельно, здесь карточка показывает базовую цену).
/// </summary>
public sealed record SellerConsoleProductRow(
    int Id, string Name, string Slug, string CategoryName, long PriceKopecks,
    bool IsActive, bool HiddenByOwner, bool VerifiedByOwner);

/// <summary>Заявка в составе карточки разработчика — последние, не вся история.</summary>
public sealed record SellerConsoleOrderRow(
    int Id, string Number, DateTime CreatedAtUtc, long TotalKopecks, OrderStatus Status);

/// <summary>
/// Карточка разработчика консоли: всё, что известно про исполнителя и его работу на площадке,
/// одним снимком. <see cref="RowVersion"/> — токен параллельного редактирования (PostgreSQL
/// <c>xmin</c>), его несёт форма правки и возвращает в update.
/// </summary>
public sealed record SellerConsoleProfile(
    int Id, string Slug, string Name, string Email, string Description,
    string? Industries, string? Stack, string PaymentTerms, string DeliveryTerms,
    SellerState State, bool Verified, DateTime? VerifiedAtUtc, DateTime CreatedAtUtc,
    string? UserId, uint RowVersion,
    int ProductCount, int OrderCount, long RevenueKopecks, int ReviewCount, int QuestionCount,
    IReadOnlyList<SellerConsoleProductRow> Products, IReadOnlyList<SellerConsoleOrderRow> Orders);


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

/// <summary>Итог изменения отметки проверки исполнителя.</summary>
public sealed record SellerVerificationResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static SellerVerificationResult Success() => new(true, []);

    public static SellerVerificationResult Failure(string error) => new(false, [error]);
}

/// <summary>
/// Поля создания разработчика консолью. <see cref="Slug"/> пустой — адрес вырабатывается из
/// названия; <see cref="Password"/> задаёт владелец, вход — по <see cref="Email"/>.
/// </summary>
public sealed record SellerCreateInput(
    string Name, string Slug, string Email, string Password, string Description,
    string? Industries, string? Stack, string PaymentTerms, string DeliveryTerms);

/// <summary>Поля правки профиля разработчика. Адрес и учётная запись здесь не меняются.</summary>
public sealed record SellerUpdateInput(
    string Name, string Description, string? Industries, string? Stack, string PaymentTerms, string DeliveryTerms);

/// <summary>Итог операции над карточкой разработчика.</summary>
public enum SellerConsoleOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>
/// Результат операции над разработчиком. <see cref="Errors"/> — понятные человеку сообщения
/// (занятый адрес, почта уже занята, остались решения), не текст исключения.
/// </summary>
public sealed record SellerConsoleOperationResult(
    SellerConsoleOperationOutcome Outcome, int SellerId, IReadOnlyList<string> Errors)
{
    public static SellerConsoleOperationResult SuccessResult(int sellerId) =>
        new(SellerConsoleOperationOutcome.Success, sellerId, []);

    public static SellerConsoleOperationResult NotFound() => new(SellerConsoleOperationOutcome.NotFound, 0, []);

    public static SellerConsoleOperationResult Failure(string error) =>
        new(SellerConsoleOperationOutcome.ValidationFailed, 0, [error]);

    public static SellerConsoleOperationResult ConflictResult() =>
        new(SellerConsoleOperationOutcome.Conflict, 0, ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
