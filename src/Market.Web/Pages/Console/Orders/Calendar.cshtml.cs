using System.Globalization;
using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Market.Web.Formatting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Orders;

/// <summary>
/// Календарь заказов площадки — режимы месяц/неделя/день/список поверх того же
/// <see cref="IOrderConsoleService"/>, что и список заказов (<see cref="IndexModel"/>), но
/// точным интервалом UTC вместо календарных дат: сутки считаются в <see cref="ProjectTimeZone"/>,
/// не в UTC. Сама сетка — обычная серверная таблица, без клиентской библиотеки календаря.
/// </summary>
[ConsolePermission(ConsolePermissions.OrdersView)]
public sealed class CalendarModel(IOrderConsoleService orderConsole, ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess)
    : PageModel
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly string[] AllowedViews = ["month", "week", "day", "list"];

    /// <summary>
    /// Сетка и списки этой страницы не сортируются — ни одна колонка не несёт <c>SortKey</c>,
    /// делегат тег-хелпера <c>data-table</c> не вызывается ни разу, но обязателен его контрактом.
    /// </summary>
    public static readonly Func<string, string, string> NoSort = (_, _) => "#";

    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<SellerConsoleItem> Sellers { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string View { get; set; } = "month";

    [BindProperty(SupportsGet = true)]
    public DateOnly? Date { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SellerId { get; set; }

    public DateOnly Anchor { get; private set; }

    public DateOnly TodayDate { get; private set; }

    public string PeriodLabel { get; private set; } = string.Empty;

    public DateOnly PreviousDate { get; private set; }

    public DateOnly NextDate { get; private set; }

    /// <summary>Заказы периода, сгруппированные по дню зоны проекта — режимы «месяц»/«неделя».</summary>
    public IReadOnlyDictionary<DateOnly, IReadOnlyList<OrderConsoleItem>> ByDay { get; private set; } =
        new Dictionary<DateOnly, IReadOnlyList<OrderConsoleItem>>();

    /// <summary>Заказы периода одним списком, по времени — режимы «день»/«список».</summary>
    public IReadOnlyList<OrderConsoleItem> Items { get; private set; } = [];

    /// <summary>Дни сетки режима «месяц»/«неделя» — целыми неделями, с соседними днями по краям месяца.</summary>
    public IReadOnlyList<DateOnly> GridDays { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        if (!AllowedViews.Contains(View))
        {
            View = "month";
        }

        Sellers = await sellerAdmin.ListAllAsync(cancellationToken);

        TodayDate = DateOnly.FromDateTime(DateTime.UtcNow.ToProjectTime());
        Anchor = Date ?? TodayDate;

        var (startLocal, endLocal) = ResolvePeriod(View, Anchor);
        var fromUtc = startLocal.ToUtc();
        var toUtc = endLocal.ToUtc();

        var parsedStatus = Enum.TryParse<OrderStatus>(Status, out var status) ? status : (OrderStatus?)null;
        var items = await orderConsole.ForPeriodAsync(fromUtc, toUtc, parsedStatus, SellerId, cancellationToken);

        if (View is "day" or "list")
        {
            Items = items;
        }
        else
        {
            var byDay = new Dictionary<DateOnly, List<OrderConsoleItem>>();
            foreach (var item in items)
            {
                var localDay = DateOnly.FromDateTime(item.CreatedAtUtc.ToProjectTime());
                if (!byDay.TryGetValue(localDay, out var list))
                {
                    list = [];
                    byDay[localDay] = list;
                }

                list.Add(item);
            }

            ByDay = byDay.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<OrderConsoleItem>)kv.Value);
            GridDays = BuildGridDays(View, startLocal, endLocal);
        }

        (PeriodLabel, PreviousDate, NextDate) = DescribePeriod(View, Anchor, startLocal, endLocal);
    }

    public string BuildUrl(string view, DateOnly date) => Url.Page("./Calendar", values: new
    {
        view,
        date = date.ToString("yyyy-MM-dd"),
        status = Status,
        sellerId = SellerId,
    })!;

    private static (DateTime StartLocal, DateTime EndLocal) ResolvePeriod(string view, DateOnly anchor)
    {
        var anchorLocal = anchor.ToDateTime(TimeOnly.MinValue);
        switch (view)
        {
            case "day":
                return (anchorLocal, anchorLocal.AddDays(1));
            case "week":
                var mondayOffset = ((int)anchorLocal.DayOfWeek + 6) % 7; // понедельник = начало недели
                var weekStart = anchorLocal.AddDays(-mondayOffset);
                return (weekStart, weekStart.AddDays(7));
            default: // "month", "list" — список показывает тот же период, что и сетка месяца
                var monthStart = new DateTime(anchor.Year, anchor.Month, 1);
                return (monthStart, monthStart.AddMonths(1));
        }
    }

    private static List<DateOnly> BuildGridDays(string view, DateTime startLocal, DateTime endLocal)
    {
        if (view == "week")
        {
            return Enumerable.Range(0, 7).Select(i => DateOnly.FromDateTime(startLocal.AddDays(i))).ToList();
        }

        // Сетка месяца — целыми неделями (Пн–Вс), с соседними днями до/после месяца без своих данных.
        var mondayOffset = ((int)startLocal.DayOfWeek + 6) % 7;
        var gridStart = startLocal.AddDays(-mondayOffset);
        var lastDayOfMonth = endLocal.AddDays(-1);
        var sundayOffset = 6 - (((int)lastDayOfMonth.DayOfWeek + 6) % 7);
        var gridEndExclusive = lastDayOfMonth.AddDays(sundayOffset + 1);

        var days = new List<DateOnly>();
        for (var d = gridStart; d < gridEndExclusive; d = d.AddDays(1))
        {
            days.Add(DateOnly.FromDateTime(d));
        }

        return days;
    }

    private static (string Label, DateOnly Previous, DateOnly Next) DescribePeriod(
        string view, DateOnly anchor, DateTime startLocal, DateTime endLocal)
    {
        switch (view)
        {
            case "day":
                return ($"{startLocal.Day} {MonthGenitive(startLocal.Month)} {startLocal.Year} г.", anchor.AddDays(-1), anchor.AddDays(1));
            case "week":
                var lastDay = endLocal.AddDays(-1);
                var weekLabel = startLocal.Month == lastDay.Month
                    ? $"{startLocal.Day} – {lastDay.Day} {MonthGenitive(lastDay.Month)} {lastDay.Year} г."
                    : $"{startLocal.Day} {MonthGenitive(startLocal.Month)} – {lastDay.Day} {MonthGenitive(lastDay.Month)} {lastDay.Year} г.";
                return (weekLabel, anchor.AddDays(-7), anchor.AddDays(7));
            default: // "month", "list"
                var name = Ru.DateTimeFormat.MonthNames[startLocal.Month - 1];
                var monthLabel = char.ToUpper(name[0], Ru) + name[1..] + " " + startLocal.Year + " г.";
                return (monthLabel, anchor.AddMonths(-1), anchor.AddMonths(1));
        }
    }

    private static string MonthGenitive(int month) => Ru.DateTimeFormat.MonthGenitiveNames[month - 1];

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
