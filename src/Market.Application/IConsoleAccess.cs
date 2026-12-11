namespace Market.Application;

/// <summary>
/// Проверка прав команды консоли — по ключам <see cref="ConsolePermissions"/> и по роли
/// команды, назначенной учётной записи. Владелец вне ролей — <see cref="HasAsync"/> для него
/// истинен для любого ключа.
/// </summary>
public interface IConsoleAccess
{
    /// <summary>Есть ли у учётной записи право с этим ключом (владельцу — всегда).</summary>
    Task<bool> HasAsync(string userId, string permissionKey, CancellationToken cancellationToken);

    /// <summary>
    /// Учётная запись — владелец (роль Identity <c>Owner</c>), вне модели ролей команды.
    /// Для маршрута без объявленного права (fail-closed) — единственный, кто его открывает.
    /// </summary>
    Task<bool> IsOwnerAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Учётная запись — владелец или сотрудник с любой назначенной ролью команды, без разбора
    /// конкретных прав. Для страниц, что делят содержимое по разделам сами (дашборд консоли) —
    /// открыты любому сотруднику, каждый раздел внутри гейтит себя отдельным ключом.
    /// </summary>
    Task<bool> IsConsoleUserAsync(string userId, CancellationToken cancellationToken);

    /// <summary>
    /// Название текущей роли команды для верхней панели консоли — «Владелец» вне модели ролей,
    /// иначе название назначенной <c>ConsoleRole</c>; «—», если сотрудник не сдал прав (не должно
    /// происходить для того, кто уже открыл консоль, но страница не обязана падать на этом).
    /// </summary>
    Task<string> GetRoleNameAsync(string userId, CancellationToken cancellationToken);
}
