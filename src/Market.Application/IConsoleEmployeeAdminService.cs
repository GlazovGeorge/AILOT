namespace Market.Application;

/// <summary>
/// Учётные записи сотрудников консоли (не продавцы — своей строки в <c>Sellers</c> нет,
/// в кабинет продавца не попадают). Владелец сюда не входит — он вне модели ролей.
/// Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IConsoleEmployeeAdminService
{
    /// <summary>
    /// Претензия «сменить пароль на следующем входе» — ставится при создании сотрудника,
    /// снимается страницей смены пароля после успешной смены. Общий контракт между
    /// реализацией (ставит/снимает) и фильтром консоли (проверяет на каждом запросе).
    /// </summary>
    const string MustChangePasswordClaimType = "console.must_change_password";

    /// <summary>Список сотрудников — почта, роль, состояние.</summary>
    Task<IReadOnlyList<ConsoleEmployeeItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Сотрудник для карточки, либо <c>null</c>, если не найден или это не сотрудник.</summary>
    Task<ConsoleEmployeeDetails?> GetAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Заводит учётную запись сотрудника: временный пароль (виден один раз в результате,
    /// дальше не восстановить — только сброс), назначенная роль сразу, смена пароля обязательна
    /// на первом входе. Почта занята другой учётной записью — <see cref="ConsoleEmployeeOperationResult.Failure"/>.
    /// </summary>
    Task<ConsoleEmployeeCreateResult> CreateAsync(string email, int consoleRoleId, CancellationToken cancellationToken);

    /// <summary>Назначает или меняет роль сотрудника.</summary>
    Task<ConsoleEmployeeOperationResult> ChangeRoleAsync(
        string userId, int consoleRoleId, CancellationToken cancellationToken);

    /// <summary>
    /// Блокирует вход немедленно (lockout Identity до предельной даты + смена security stamp —
    /// активные сессии не доживают до конца cookie). Роль остаётся — разблокировка её не требует.
    /// Отказ: собственная учётная запись, последний активный сотрудник с <see cref="ConsolePermissions.TeamManage"/>.
    /// </summary>
    Task<ConsoleEmployeeOperationResult> BlockAsync(
        string userId, string actingUserId, CancellationToken cancellationToken);

    /// <summary>Снимает блокировку.</summary>
    Task<ConsoleEmployeeOperationResult> UnblockAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Деактивирует сотрудника: вход заблокирован, роль снята (нулевые права даже при случайном
    /// снятии блокировки) — учётная запись не удаляется физически, ссылки на неё из аудита
    /// остаются читаемыми вечно. Те же отказы, что у <see cref="BlockAsync"/>.
    /// </summary>
    Task<ConsoleEmployeeOperationResult> DeactivateAsync(
        string userId, string actingUserId, CancellationToken cancellationToken);
}

/// <summary>Состояние учётной записи сотрудника.</summary>
public enum ConsoleEmployeeStatus
{
    Active,
    Blocked,
    Deactivated,
}

/// <summary>Строка списка сотрудников.</summary>
public sealed record ConsoleEmployeeItem(
    string UserId, string Email, int? ConsoleRoleId, string RoleName, ConsoleEmployeeStatus Status);

/// <summary>Сотрудник для карточки.</summary>
public sealed record ConsoleEmployeeDetails(
    string UserId, string Email, int? ConsoleRoleId, string RoleName, ConsoleEmployeeStatus Status);

/// <summary>Итог операции над сотрудником.</summary>
public enum ConsoleEmployeeOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
}

/// <summary>Результат операции. <see cref="Errors"/> — понятное пользователю сообщение.</summary>
public sealed record ConsoleEmployeeOperationResult(ConsoleEmployeeOperationOutcome Outcome, IReadOnlyList<string> Errors)
{
    public bool Succeeded => Outcome == ConsoleEmployeeOperationOutcome.Success;

    public static ConsoleEmployeeOperationResult Success() => new(ConsoleEmployeeOperationOutcome.Success, []);

    public static ConsoleEmployeeOperationResult NotFound() => new(ConsoleEmployeeOperationOutcome.NotFound, []);

    public static ConsoleEmployeeOperationResult Failure(string error) =>
        new(ConsoleEmployeeOperationOutcome.ValidationFailed, [error]);
}

/// <summary>
/// Итог создания сотрудника. <see cref="TemporaryPassword"/> — виден только в этом результате,
/// нигде не сохраняется в открытом виде; владелец передаёт его сотруднику сам, не через письмо.
/// </summary>
public sealed record ConsoleEmployeeCreateResult(
    bool Succeeded, IReadOnlyList<string> Errors, string? UserId = null, string? TemporaryPassword = null)
{
    public static ConsoleEmployeeCreateResult Success(string userId, string temporaryPassword) =>
        new(true, [], userId, temporaryPassword);

    public static ConsoleEmployeeCreateResult Failure(string error) => new(false, [error]);
}
