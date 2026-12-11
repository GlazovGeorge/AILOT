using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console;

[ConsoleUserOnly]
public class IndexModel(IConsoleDashboardService dashboard, IConsoleAccess consoleAccess, ILogger<IndexModel> logger)
    : PageModel
{
    public bool CanViewOrders { get; private set; }

    public bool CanViewSellers { get; private set; }

    public bool CanViewProducts { get; private set; }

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

    public string ActiveSellersUrl { get; private set; } = string.Empty;

    public string PublishedProductsUrl { get; private set; } = string.Empty;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        CanViewOrders = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersView, cancellationToken);
        CanViewSellers = await consoleAccess.HasAsync(userId, ConsolePermissions.SellersView, cancellationToken);
        CanViewProducts = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsView, cancellationToken);

        (var start, var end) = ResolvePeriod();
        PeriodStart = start;
        PeriodEnd = end;

        OrdersListUrl = $"/console/orders?dateFrom={PeriodStart:yyyy-MM-dd}&dateTo={PeriodEnd:yyyy-MM-dd}";
        ActiveSellersUrl = "/console/sellers/all?state=Active";
        PublishedProductsUrl = "/console/products?published=true&hidden=false";

        try
        {
            Metrics = await dashboard.GetAsync(PeriodStart, PeriodEnd, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Единственное оправданное «на всякий случай» на этой странице: карточка прямо
            // требует различать «период пуст» (нули) и «данные не получены» (ошибка) —
            // без общего перехвата дашборд не смог бы показать это отдельное состояние.
            logger.LogError(ex, "Не удалось получить показатели дашборда консоли за {Start}..{End}", start, end);
            HasError = true;
        }
    }

    public string StatusUrl(Market.Domain.OrderStatus status) => $"{OrdersListUrl}&status={status}";

    private (DateOnly Start, DateOnly End) ResolvePeriod()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return Period switch
        {
            "7d" => (today.AddDays(-6), today),
            "30d" => (today.AddDays(-29), today),
            "custom" when DateFrom is not null && DateTo is not null && DateFrom <= DateTo => (DateFrom.Value, DateTo.Value),
            _ => (today, today),
        };
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
