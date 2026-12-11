using Market.Domain;

namespace Market.Application;

/// <summary>
/// Клиентская база консоли владельца: список, карточка с вкладками, ручное создание, удаление.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface ICustomerConsoleService
{
    /// <summary>Страница клиентов по фильтру.</summary>
    Task<CustomerConsolePage> ListAsync(
        CustomerConsoleFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Клиент для карточки — вкладки «Основные»/«Заказы»/«Юрлица», либо <c>null</c>, если не найден.</summary>
    Task<CustomerConsoleDetails?> GetAsync(int customerId, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт клиента вручную. <paramref name="consentBasis"/> — заполнено только если владелец
    /// сразу фиксирует согласие (без основания согласие не проставляется, см. <see cref="Customer.SetConsent"/>).
    /// </summary>
    Task<CustomerConsoleOperationResult> CreateAsync(
        string name, string? email, string? phone, string? comment, string? consentBasis,
        CancellationToken cancellationToken);

    /// <summary>
    /// Обновляет профиль клиента. <paramref name="rowVersion"/> — токен параллельного
    /// редактирования, снятый при открытии карточки.
    /// </summary>
    Task<CustomerConsoleOperationResult> UpdateAsync(
        int id, string name, string? email, string? phone, string? comment, uint rowVersion,
        CancellationToken cancellationToken);

    /// <summary>
    /// Блокирует клиента (только активного). Причина обязательна, хранится в записи; в журнал
    /// действий попадает только факт — без причины и ПДн. <paramref name="rowVersion"/> — токен
    /// записи, снятый при открытии карточки: запись, изменённая между открытием и действием, — конфликт.
    /// </summary>
    Task<CustomerConsoleOperationResult> BlockAsync(
        int id, string reason, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>Снимает блокировку клиента. Конфликт токена — как у <see cref="BlockAsync"/>.</summary>
    Task<CustomerConsoleOperationResult> UnblockAsync(
        int id, uint rowVersion, string actingUserId, string actingUserName, CancellationToken cancellationToken);

    /// <summary>
    /// Отмечает проверку документов клиента: тип документа, момент и автор (снимок имени).
    /// Файлы не принимаются. В журнал действий — факт без ПДн.
    /// </summary>
    Task<CustomerConsoleOperationResult> MarkDocumentsCheckedAsync(
        int id, string documentType, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет клиента. Заказы не удаляются — снимок контактов в них остаётся читаемым,
    /// <c>Orders.CustomerId</c> становится <c>NULL</c> (правило на стороне БД, <c>ON DELETE SET NULL</c>).
    /// </summary>
    Task<CustomerConsoleOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Фильтр списка клиентов. Пустое/<c>null</c>-поле — фильтр не применяется.</summary>
public sealed record CustomerConsoleFilter(string? Search, CustomerStatus? Status);

/// <summary>Одна страница списка клиентов.</summary>
public sealed record CustomerConsolePage(IReadOnlyList<CustomerConsoleItem> Items, int TotalCount);

/// <summary>Строка списка клиентов.</summary>
public sealed record CustomerConsoleItem(
    int Id, string Name, string? Email, string? Phone, int OrderCount, DateTime CreatedAtUtc, CustomerStatus Status);

/// <summary>Строка вкладки «Заказы» карточки клиента.</summary>
public sealed record CustomerConsoleOrder(
    int OrderId, string Number, DateTime CreatedAtUtc, long TotalKopecks, OrderStatus Status,
    DateTime? ConsentAcceptedAtUtc);

/// <summary>Строка вкладки «Юрлица» карточки клиента — только чтение, заполняется экраном юрлиц.</summary>
public sealed record CustomerConsoleCompany(int Id, string Name, string Inn);

/// <summary>Карточка клиента для консоли.</summary>
public sealed record CustomerConsoleDetails(
    int Id, string Name, string? Email, string? Phone, string Comment, CustomerStatus Status,
    DateTime CreatedAtUtc, DateTime? ManualConsentAtUtc, string? ManualConsentBasis, uint RowVersion,
    IReadOnlyList<CustomerConsoleOrder> Orders, IReadOnlyList<CustomerConsoleCompany> Companies,
    string? BlockReason, DateTime? BlockedAtUtc,
    string? DocumentCheckType, DateTime? DocumentCheckAtUtc, string? DocumentCheckByUserName);

/// <summary>Итог операции над клиентом.</summary>
public enum CustomerConsoleOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>
/// Результат операции. <see cref="Errors"/> — понятное пользователю сообщение, не текст исключения.
/// <see cref="Conflict"/> отдельно от прочих ошибок: запись изменена другим пользователем между
/// открытием формы и сохранением, ввод не потерян.
/// </summary>
public sealed record CustomerConsoleOperationResult(
    CustomerConsoleOperationOutcome Outcome, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public bool Succeeded => Outcome == CustomerConsoleOperationOutcome.Success;

    public bool Conflict => Outcome == CustomerConsoleOperationOutcome.Conflict;

    public static CustomerConsoleOperationResult Success() => new(CustomerConsoleOperationOutcome.Success, []);

    public static CustomerConsoleOperationResult CreatedResult(int id) =>
        new(CustomerConsoleOperationOutcome.Success, [], id);

    public static CustomerConsoleOperationResult NotFound() => new(CustomerConsoleOperationOutcome.NotFound, []);

    public static CustomerConsoleOperationResult Failure(string error) =>
        new(CustomerConsoleOperationOutcome.ValidationFailed, [error]);

    public static CustomerConsoleOperationResult ConflictResult() => new(
        CustomerConsoleOperationOutcome.Conflict,
        ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
