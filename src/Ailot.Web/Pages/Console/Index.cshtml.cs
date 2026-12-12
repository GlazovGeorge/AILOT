using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console;

/// <summary>
/// Главная кабинета сотрудника: сводка площадки за выбранный период и быстрые действия.
/// Кабинет один, вид у него свой у каждого вида сотрудника — заголовок называет роль, разделы
/// меню и кнопки создания отбираются правами, поэтому менеджер заявок, модератор, контент-менеджер
/// и владелец видят разные рабочие места.
/// </summary>
[ConsoleUserOnly]
public class IndexModel(IConsoleDashboardService dashboard, IConsoleAccess consoleAccess, ILogger<IndexModel> logger)
    : PageModel
{
    /// <summary>
    /// Право на создание и правку разработчика. Ключ объявлен в <see cref="ConsolePermissions"/>
    /// вместе с разделом; здесь строка, потому что сводка обязана собираться независимо от того,
    /// выложен ли уже экран раздела — кнопка просто останется скрытой.
    /// </summary>
    private const string SellersManagePermission = "sellers.manage";

    /// <summary>Право на создание решения — ключ раздела «Решения» (см. сноску выше).</summary>
    private const string ProductsEditPermission = "products.edit";

    public bool CanViewOrders { get; private set; }

    public bool CanViewSellers { get; private set; }

    public bool CanViewProducts { get; private set; }

    public bool CanViewCustomers { get; private set; }

    public bool CanManageSellers { get; private set; }

    public bool CanCreateProducts { get; private set; }

    public bool CanCreateCustomers { get; private set; }

    public string CabinetTitle { get; private set; } = "Кабинет";

    public string RoleName { get; private set; } = "—";

    public DashboardMetrics? Metrics { get; private set; }

    public bool HasError { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Period { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    public DateOnly PeriodStart { get; private set; }

    public DateOnly PeriodEnd { get; private set; }

    public string OrdersListUrl { get; private set; } = string.Empty;

    public string DevelopersUrl { get; private set; } = "/console/developers";

    public string SolutionsUrl { get; private set; } = "/console/solutions";

    public string CustomersUrl { get; private set; } = "/console/customers";

    public string PendingApplicationsUrl { get; private set; } = "/console/developers?state=Pending";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        CanViewOrders = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersView, cancellationToken);
        CanViewSellers = await consoleAccess.HasAsync(userId, ConsolePermissions.SellersView, cancellationToken);
        CanViewProducts = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsView, cancellationToken);
        CanViewCustomers = await consoleAccess.HasAsync(userId, ConsolePermissions.CustomersView, cancellationToken);
        CanManageSellers = await consoleAccess.HasAsync(userId, SellersManagePermission, cancellationToken);
        CanCreateProducts = await consoleAccess.HasAsync(userId, ProductsEditPermission, cancellationToken);
        CanCreateCustomers = await consoleAccess.HasAsync(userId, ConsolePermissions.CustomersEdit, cancellationToken);

        RoleName = await consoleAccess.GetRoleNameAsync(userId, cancellationToken);
        var isOwner = await consoleAccess.IsOwnerAsync(userId, cancellationToken);
        CabinetTitle = isOwner ? "Кабинет владельца" : $"Кабинет · {RoleName}";

        (var start, var end) = ResolvePeriod();
        PeriodStart = start;
        PeriodEnd = end;

        OrdersListUrl = $"/console/orders?dateFrom={PeriodStart:yyyy-MM-dd}&dateTo={PeriodEnd:yyyy-MM-dd}";

        try
        {
            Metrics = await dashboard.GetAsync(PeriodStart, PeriodEnd, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Единственное оправданное «на всякий случай» на этой странице: карточка прямо
            // требует различать «период пуст» (нули) и «данные не получены» (ошибка) —
            // без общего перехвата сводка не смогла бы показать это отдельное состояние.
            logger.LogError(ex, "Не удалось получить показатели кабинета за {Start}..{End}", start, end);
            HasError = true;
        }
    }

    public string StatusUrl(Ailot.Domain.OrderStatus status) => $"{OrdersListUrl}&status={status}";

    private (DateOnly Start, DateOnly End) ResolvePeriod()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Period switch
        {
            "today" => (today, today),
            "7d" => (today.AddDays(-6), today),
            "custom" when DateFrom is not null && DateTo is not null && DateFrom <= DateTo => (DateFrom.Value, DateTo.Value),
            // Пустой период (первый заход) — месяц: та же величина, что по умолчанию в фильтре.
            _ => (today.AddDays(-29), today),
        };
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
