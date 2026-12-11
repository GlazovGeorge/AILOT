namespace Market.Application;

/// <summary>
/// Юрлица клиентов консоли: список, форма с ИНН, привязка к клиенту. Справочная запись —
/// платёжных реквизитов и документооборота платформа не ведёт. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface ICustomerCompanyAdminService
{
    /// <summary>Страница юрлиц по поиску (часть названия или ИНН).</summary>
    Task<CustomerCompanyAdminPage> ListAsync(
        string? search, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Юрлица одного клиента — для вкладки «Юрлица» его карточки.</summary>
    Task<IReadOnlyList<CustomerCompanyAdminItem>> ListByCustomerAsync(int customerId, CancellationToken cancellationToken);

    /// <summary>Юрлицо для карточки редактирования, либо <c>null</c>, если не найдено.</summary>
    Task<CustomerCompanyAdminItem?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Клиенты по части имени, почты или телефона — для поиска клиента на форме юрлица без
    /// выпадающего списка на тысячу строк. Пустой поиск — пустой список, не первые попавшиеся.
    /// </summary>
    Task<IReadOnlyList<CustomerSearchOption>> SearchCustomersAsync(string? search, CancellationToken cancellationToken);

    /// <summary>Клиент по идентификатору — подтвердить выбор до создания юрлица.</summary>
    Task<CustomerSearchOption?> GetCustomerOptionAsync(int customerId, CancellationToken cancellationToken);

    /// <summary>Создаёт юрлицо у клиента. ИНН не из 10/12 цифр — <see cref="CustomerCompanyOperationResult.Failure"/>.</summary>
    Task<CustomerCompanyOperationResult> CreateAsync(
        int customerId, string name, string inn, CancellationToken cancellationToken);

    /// <summary>
    /// Обновляет название и ИНН. <paramref name="rowVersion"/> — токен параллельного
    /// редактирования, снятый при открытии карточки.
    /// </summary>
    Task<CustomerCompanyOperationResult> UpdateAsync(
        int id, string name, string inn, uint rowVersion, CancellationToken cancellationToken);

    /// <summary>Удаляет юрлицо. Ничто на него не ссылается — ограничений нет.</summary>
    Task<CustomerCompanyOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken);
}

/// <summary>Одна страница списка юрлиц.</summary>
public sealed record CustomerCompanyAdminPage(IReadOnlyList<CustomerCompanyAdminItem> Items, int TotalCount);

/// <summary>Строка списка/карточки юрлица — с именем клиента для ссылки на его карточку.</summary>
public sealed record CustomerCompanyAdminItem(
    int Id, int CustomerId, string CustomerName, string Name, string Inn, uint RowVersion);

/// <summary>Вариант выбора клиента при поиске (без контактов — их не нужно показывать здесь).</summary>
public sealed record CustomerSearchOption(int Id, string Name);

/// <summary>Итог операции над юрлицом.</summary>
public enum CustomerCompanyOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>Результат операции. <see cref="Errors"/> — понятное пользователю сообщение, не текст исключения.</summary>
public sealed record CustomerCompanyOperationResult(
    CustomerCompanyOperationOutcome Outcome, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public bool Succeeded => Outcome == CustomerCompanyOperationOutcome.Success;

    public bool Conflict => Outcome == CustomerCompanyOperationOutcome.Conflict;

    public static CustomerCompanyOperationResult Success() => new(CustomerCompanyOperationOutcome.Success, []);

    public static CustomerCompanyOperationResult CreatedResult(int id) =>
        new(CustomerCompanyOperationOutcome.Success, [], id);

    public static CustomerCompanyOperationResult NotFound() => new(CustomerCompanyOperationOutcome.NotFound, []);

    public static CustomerCompanyOperationResult Failure(string error) =>
        new(CustomerCompanyOperationOutcome.ValidationFailed, [error]);

    public static CustomerCompanyOperationResult ConflictResult() => new(
        CustomerCompanyOperationOutcome.Conflict,
        ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
