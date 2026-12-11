namespace Market.Web.ConsoleShell;

/// <summary>
/// Страница открыта любому сотруднику с любой ролью команды (и владельцу), без разбора
/// конкретного права — для страниц, что сами делят содержимое по разделам своим ключом
/// (дашборд консоли: заказы/продавцы/товары гейтятся отдельно внутри одной страницы).
/// Отдельно от <see cref="ConsolePermissionAttribute"/>, не взаимозаменяемо: этот атрибут не
/// проверяет ни одного конкретного ключа.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class ConsoleUserOnlyAttribute : Attribute;
