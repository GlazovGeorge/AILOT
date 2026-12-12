using Ailot.Application;

namespace Ailot.Web.ConsoleShell;

/// <summary>
/// Пункт меню консоли. <see cref="PermissionKey"/> — <c>null</c>, если пункт виден любому
/// сотруднику консоли (не разбирая прав, например дашборд); иначе скрыт без этого права —
/// скрытие следствие, сервер каждой страницы проверяет право заново (см. <see cref="ConsolePermissionPageFilter"/>).
/// </summary>
public sealed record ConsoleNavItem(string Text, string Url, string? PermissionKey = null);

/// <summary>
/// Группа меню консоли. С <see cref="Url"/> — прямая ссылка (например, «Дашборд»); с непустым
/// <see cref="Items"/> — раскрываемая группа, видимость которой считается по её пунктам (группа
/// без ни одного видимого пункта не рисуется вовсе). Раскрытость групп хранится в
/// <c>localStorage</c> браузером, не сервером.
/// </summary>
public sealed record ConsoleNavGroup(string Text, string? Url, string? PermissionKey, IReadOnlyList<ConsoleNavItem> Items);

/// <summary>
/// Меню левой панели консоли — преемственность со старой админкой (порядок групп сохранён).
/// Группа или пункт, ведущий на ещё не построенный экран, в списке не значится — в навигации
/// только готовое; экран, который заводит новая работу, дописывает сюда свой пункт.
/// </summary>
public static class ConsoleMenu
{
    public static readonly IReadOnlyList<ConsoleNavGroup> Groups =
    [
        new ConsoleNavGroup("Дашборд", "/console", null, []),
        new ConsoleNavGroup("Каталог", null, null,
        [
            new ConsoleNavItem("Заявки", "/console/sellers", ConsolePermissions.SellersView),
            new ConsoleNavItem("Исполнители", "/console/sellers/all", ConsolePermissions.SellersView),
            new ConsoleNavItem("Направления", "/console/categories", ConsolePermissions.CategoriesEdit),
            new ConsoleNavItem("Решения", "/console/products", ConsolePermissions.ProductsView),
            new ConsoleNavItem("Страницы", "/console/pages", ConsolePermissions.PagesEdit),
        ]),
        new ConsoleNavGroup("Доверие", null, null,
        [
            new ConsoleNavItem("Пилоты и кейсы", "/console/trust", ConsolePermissions.ProductsView),
        ]),
        new ConsoleNavGroup("Заявки", null, null,
        [
            new ConsoleNavItem("Заявки", "/console/orders", ConsolePermissions.OrdersView),
            new ConsoleNavItem("Календарь заявок", "/console/orders/calendar", ConsolePermissions.OrdersView),
        ]),
        new ConsoleNavGroup("Клиенты", null, null,
        [
            new ConsoleNavItem("Клиенты", "/console/customers", ConsolePermissions.CustomersView),
            new ConsoleNavItem("Юрлица", "/console/companies", ConsolePermissions.CustomersView),
        ]),
        new ConsoleNavGroup("Команда", null, null,
        [
            new ConsoleNavItem("Сотрудники", "/console/employees", ConsolePermissions.TeamManage),
            new ConsoleNavItem("Роли", "/console/roles", ConsolePermissions.TeamManage),
        ]),
        new ConsoleNavGroup("Маркетинг", null, null,
        [
            new ConsoleNavItem("Отзывы", "/console/reviews", ConsolePermissions.ReviewsModerate),
            new ConsoleNavItem("Вопросы о товарах", "/console/questions", ConsolePermissions.QuestionsDelete),
            new ConsoleNavItem("Баннеры", "/console/banners", ConsolePermissions.PromoEdit),
            new ConsoleNavItem("Подборки", "/console/collections", ConsolePermissions.PromoEdit),
            new ConsoleNavItem("Реферальные программы", "/console/referrals", ConsolePermissions.ReferralsEdit),
            new ConsoleNavItem("SEO площадки", "/console/seo", ConsolePermissions.SeoEdit),
        ]),
        new ConsoleNavGroup("Аналитика", null, null,
        [
            new ConsoleNavItem("Путь клиента", "/console/analytics/journey", ConsolePermissions.CustomersView),
            new ConsoleNavItem("Отчёты", "/console/reports", ConsolePermissions.ReportsView),
        ]),
        new ConsoleNavGroup("Система", null, null,
        [
            new ConsoleNavItem("Словари", "/console/dictionaries", ConsolePermissions.DictionariesEdit),
            new ConsoleNavItem("Фоновые операции", "/console/jobs", ConsolePermissions.JobsRetry),
        ]),
        new ConsoleNavGroup("Дизайн", "/console/design", ConsolePermissions.DesignView, []),
        new ConsoleNavGroup("Лог действий", "/console/audit", ConsolePermissions.AuditView, []),
        new ConsoleNavGroup("Настройки", "/console/settings", ConsolePermissions.SettingsView, []),
    ];

    /// <summary>
    /// Меню, отфильтрованное правами <paramref name="userId"/> — группа-ссылка без права видна
    /// не показывается вовсе, раскрываемая группа без ни одного видимого пункта тоже. Скрытие
    /// не заменяет проверку на сервере при заходе на саму страницу (её делает
    /// <see cref="ConsolePermissionPageFilter"/> независимо от того, показано ли меню).
    /// </summary>
    public static async Task<IReadOnlyList<ConsoleNavGroup>> VisibleGroupsAsync(
        IConsoleAccess consoleAccess, string userId, CancellationToken cancellationToken)
    {
        var visible = new List<ConsoleNavGroup>();
        foreach (var group in Groups)
        {
            if (group.Items.Count == 0)
            {
                if (await IsVisibleAsync(consoleAccess, userId, group.PermissionKey, cancellationToken))
                {
                    visible.Add(group);
                }

                continue;
            }

            var visibleItems = new List<ConsoleNavItem>();
            foreach (var item in group.Items)
            {
                if (await IsVisibleAsync(consoleAccess, userId, item.PermissionKey, cancellationToken))
                {
                    visibleItems.Add(item);
                }
            }

            if (visibleItems.Count > 0)
            {
                visible.Add(group with { Items = visibleItems });
            }
        }

        return visible;
    }

    private static Task<bool> IsVisibleAsync(
        IConsoleAccess consoleAccess, string userId, string? permissionKey, CancellationToken cancellationToken) =>
        permissionKey is null
            ? consoleAccess.IsConsoleUserAsync(userId, cancellationToken)
            : consoleAccess.HasAsync(userId, permissionKey, cancellationToken);
}
