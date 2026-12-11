using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Sellers;

[ConsolePermission(ConsolePermissions.SellersView)]
public class AllModel(ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<SellerConsoleItem> Rows { get; private set; } = [];

    public int TotalCount { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? State { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Sort { get; set; } = "name";

    [BindProperty(SupportsGet = true)]
    public string Dir { get; set; } = "asc";

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? PageSize { get; set; }

    public PagerViewModel Pager { get; private set; } = null!;

    public IReadOnlyList<FilterChip> Chips { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.SellersView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var all = await sellerAdmin.ListAllAsync(cancellationToken);

        var parsedState = Enum.TryParse<SellerState>(State, out var state) ? state : (SellerState?)null;
        var filtered = all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            filtered = filtered.Where(s =>
                s.Name.Contains(Q, StringComparison.OrdinalIgnoreCase)
                || s.Email.Contains(Q, StringComparison.OrdinalIgnoreCase));
        }

        if (parsedState is not null)
        {
            filtered = filtered.Where(s => s.State == parsedState);
        }

        IEnumerable<SellerConsoleItem> sorted = Sort switch
        {
            "state" => filtered.OrderBy(s => s.State),
            "productCount" => filtered.OrderBy(s => s.ProductCount),
            "orderCount" => filtered.OrderBy(s => s.OrderCount),
            "createdAt" => filtered.OrderBy(s => s.CreatedAtUtc),
            _ => filtered.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase),
        };
        if (Dir == "desc")
        {
            sorted = sorted.Reverse();
        }

        var sortedList = sorted.ToList();
        TotalCount = sortedList.Count;

        var page = Math.Max(1, PageNumber);
        Rows = sortedList.Skip((page - 1) * effectivePageSize).Take(effectivePageSize).ToList();

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = TotalCount,
            BuildUrl = (p, ps) => Url.Page("./All", values: new
            {
                q = Q,
                state = State,
                sort = Sort,
                dir = Dir,
                page = p ?? page,
                pageSize = ps ?? effectivePageSize,
            })!,
        };

        var chips = new List<FilterChip>();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            chips.Add(new FilterChip($"Поиск: «{Q}»", Url.Page("./All", values: new { state = State, sort = Sort, dir = Dir })!));
        }

        if (parsedState is not null)
        {
            chips.Add(new FilterChip($"Состояние: {SellerStateLabels.Get(parsedState.Value)}", Url.Page("./All", values: new { q = Q, sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    public string BuildSortUrl(string key, string direction) =>
        Url.Page("./All", values: new { q = Q, state = State, sort = key, dir = direction, page = 1, pageSize = PageSize })!;
}
