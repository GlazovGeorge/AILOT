using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Market.Web.Pages.Cabinet.Orders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Orders;

[ConsolePermission(ConsolePermissions.OrdersView)]
public class IndexModel(IOrderConsoleService orderConsole, ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess)
    : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public bool CanExport { get; private set; }

    public IReadOnlyList<OrderConsoleItem> Rows { get; private set; } = [];

    public IReadOnlyList<SellerConsoleItem> Sellers { get; private set; } = [];

    public string? ExportUrl { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Number { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SellerId { get; set; }

    [BindProperty(SupportsGet = true, Name = "checkout")]
    public Guid? CheckoutReference { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Sort { get; set; } = "date";

    [BindProperty(SupportsGet = true)]
    public string Dir { get; set; } = "desc";

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? PageSize { get; set; }

    public PagerViewModel Pager { get; private set; } = null!;

    public IReadOnlyList<FilterChip> Chips { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        CanExport = await consoleAccess.HasAsync(userId, ConsolePermissions.OrdersExport, cancellationToken);
        Sellers = await sellerAdmin.ListAllAsync(cancellationToken);

        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var parsedStatus = Enum.TryParse<OrderStatus>(Status, out var status) ? status : (OrderStatus?)null;
        var filter = new OrderConsoleFilter(Number, DateFrom, DateTo, parsedStatus, SellerId, CheckoutReference);

        var page = Math.Max(1, PageNumber);
        var result = await orderConsole.ListAsync(filter, Sort, Dir, page, effectivePageSize, cancellationToken);
        Rows = result.Items;

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                number = Number,
                dateFrom = DateFrom,
                dateTo = DateTo,
                status = Status,
                sellerId = SellerId,
                checkout = CheckoutReference,
                sort = Sort,
                dir = Dir,
                page = p ?? page,
                pageSize = ps ?? effectivePageSize,
            })!,
        };

        if (CanExport)
        {
            ExportUrl = Url.Page("./Index", "Export", new
            {
                number = Number,
                dateFrom = DateFrom,
                dateTo = DateTo,
                status = Status,
                sellerId = SellerId,
                checkout = CheckoutReference,
            });
        }

        var chips = new List<FilterChip>();
        if (!string.IsNullOrWhiteSpace(Number))
        {
            chips.Add(new FilterChip(
                $"Номер: «{Number}»",
                Url.Page("./Index", values: new { dateFrom = DateFrom, dateTo = DateTo, status = Status, sellerId = SellerId, checkout = CheckoutReference, sort = Sort, dir = Dir })!));
        }

        if (DateFrom is not null || DateTo is not null)
        {
            var label = DateFrom is not null && DateTo is not null
                ? $"Период: {DateFrom:dd.MM.yyyy} — {DateTo:dd.MM.yyyy}"
                : DateFrom is not null
                    ? $"С {DateFrom:dd.MM.yyyy}"
                    : $"По {DateTo:dd.MM.yyyy}";
            chips.Add(new FilterChip(
                label,
                Url.Page("./Index", values: new { number = Number, status = Status, sellerId = SellerId, checkout = CheckoutReference, sort = Sort, dir = Dir })!));
        }

        if (parsedStatus is not null)
        {
            chips.Add(new FilterChip(
                $"Статус: {OrderStatusDisplay.Name(parsedStatus.Value)}",
                Url.Page("./Index", values: new { number = Number, dateFrom = DateFrom, dateTo = DateTo, sellerId = SellerId, checkout = CheckoutReference, sort = Sort, dir = Dir })!));
        }

        if (SellerId is not null)
        {
            var sellerName = Sellers.FirstOrDefault(s => s.Id == SellerId)?.Name ?? $"#{SellerId}";
            chips.Add(new FilterChip(
                $"Продавец: {sellerName}",
                Url.Page("./Index", values: new { number = Number, dateFrom = DateFrom, dateTo = DateTo, status = Status, checkout = CheckoutReference, sort = Sort, dir = Dir })!));
        }

        if (CheckoutReference is not null)
        {
            chips.Add(new FilterChip(
                "Оформление: остальные заказы",
                Url.Page("./Index", values: new { number = Number, dateFrom = DateFrom, dateTo = DateTo, status = Status, sellerId = SellerId, sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    [ConsolePermission(ConsolePermissions.OrdersExport)]
    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        if (!await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.OrdersExport, cancellationToken))
        {
            return Forbid();
        }

        var parsedStatus = Enum.TryParse<OrderStatus>(Status, out var status) ? status : (OrderStatus?)null;
        var filter = new OrderConsoleFilter(Number, DateFrom, DateTo, parsedStatus, SellerId, CheckoutReference);
        var rows = await orderConsole.ExportAsync(filter, cancellationToken);

        var csvBytes = OrderCsvWriter.Write(rows);
        var fileName = OrderCsvWriter.BuildFileName(Number, DateFrom, DateTo, parsedStatus, SellerId);
        return File(csvBytes, "text/csv", fileName);
    }

    public string BuildSortUrl(string key, string direction) => Url.Page("./Index", values: new
    {
        number = Number,
        dateFrom = DateFrom,
        dateTo = DateTo,
        status = Status,
        sellerId = SellerId,
        checkout = CheckoutReference,
        sort = key,
        dir = direction,
        page = 1,
        pageSize = PageSize,
    })!;

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
