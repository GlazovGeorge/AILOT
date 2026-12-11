namespace Market.Web.ConsoleShell;

/// <summary>
/// Право консоли, которым закрыт этот класс страницы или отдельный обработчик (например,
/// <c>OnPostHideAsync</c>, если оно строже права всей страницы). Отсутствие атрибута — не
/// «без ограничений», а «только владельцу» (<see cref="ConsolePermissionPageFilter"/>,
/// fail-closed): новый экран без объявленного права никому из сотрудников не открыт.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class ConsolePermissionAttribute(string permissionKey) : Attribute
{
    public string PermissionKey { get; } = permissionKey;
}
