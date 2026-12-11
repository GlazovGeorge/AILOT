namespace Market.Application;

/// <summary>
/// Роли команды консоли — матрица прав по ключам <see cref="ConsolePermissions"/>. Защищённая
/// роль («Администратор», сид) не переименовывается, не удаляется и не лишается
/// <see cref="ConsolePermissions.TeamManage"/>. Реализация — в <c>Market.Infrastructure</c>.
/// </summary>
public interface IConsoleRoleAdminService
{
    /// <summary>Список ролей — имя, число прав, число людей с этой ролью.</summary>
    Task<IReadOnlyList<ConsoleRoleAdminItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Роль для карточки редактирования, либо <c>null</c>, если не найдена.</summary>
    Task<ConsoleRoleAdminDetails?> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Создаёт роль. Пустое имя или занятое имя — <see cref="ConsoleRoleOperationResult.Failure"/>.</summary>
    Task<ConsoleRoleOperationResult> CreateAsync(
        string name, IReadOnlyList<string> permissionKeys, CancellationToken cancellationToken);

    /// <summary>
    /// Переименовывает роль и заменяет набор прав целиком. Защищённая роль: имя не меняется,
    /// <see cref="ConsolePermissions.TeamManage"/> остаётся в наборе — иначе отказ, не тихая
    /// правка запроса. <paramref name="rowVersion"/> — токен параллельного редактирования.
    /// </summary>
    Task<ConsoleRoleOperationResult> UpdateAsync(
        int id, string name, IReadOnlyList<string> permissionKeys, uint rowVersion, CancellationToken cancellationToken);

    /// <summary>Удаляет роль. Защищённая роль или роль с назначенными людьми — отказ.</summary>
    Task<ConsoleRoleOperationResult> DeleteAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Строка списка ролей.</summary>
public sealed record ConsoleRoleAdminItem(int Id, string Name, bool IsProtected, int PermissionCount, int PeopleCount);

/// <summary>Роль для карточки — полный набор выданных ключей.</summary>
public sealed record ConsoleRoleAdminDetails(
    int Id, string Name, bool IsProtected, IReadOnlyList<string> PermissionKeys, uint RowVersion);

/// <summary>Итог операции над ролью.</summary>
public enum ConsoleRoleOperationOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Conflict,
}

/// <summary>Результат операции. <see cref="Errors"/> — понятное пользователю сообщение, не текст исключения.</summary>
public sealed record ConsoleRoleOperationResult(
    ConsoleRoleOperationOutcome Outcome, IReadOnlyList<string> Errors, int? CreatedId = null)
{
    public bool Succeeded => Outcome == ConsoleRoleOperationOutcome.Success;

    public bool Conflict => Outcome == ConsoleRoleOperationOutcome.Conflict;

    public static ConsoleRoleOperationResult Success() => new(ConsoleRoleOperationOutcome.Success, []);

    public static ConsoleRoleOperationResult CreatedResult(int id) =>
        new(ConsoleRoleOperationOutcome.Success, [], id);

    public static ConsoleRoleOperationResult NotFound() => new(ConsoleRoleOperationOutcome.NotFound, []);

    public static ConsoleRoleOperationResult Failure(string error) =>
        new(ConsoleRoleOperationOutcome.ValidationFailed, [error]);

    public static ConsoleRoleOperationResult ConflictResult() => new(
        ConsoleRoleOperationOutcome.Conflict,
        ["Запись изменена другим пользователем — проверьте и сохраните ещё раз."]);
}
