using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Customers;

[ConsolePermission(ConsolePermissions.CustomersView)]
public class IndexModel(ICustomerConsoleService customerConsole, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<CustomerConsoleItem> Rows { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Sort { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Dir { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? PageSize { get; set; }

    public PagerViewModel Pager { get; private set; } = null!;

    public IReadOnlyList<FilterChip> Chips { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.CustomersView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Sort ??= "name";
        Dir ??= "asc";

        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var status = ParseStatus(Status);
        var filter = new CustomerConsoleFilter(Search, status);

        var page = Math.Max(1, PageNumber);
        var result = await customerConsole.ListAsync(filter, Sort, Dir, page, effectivePageSize, cancellationToken);
        Rows = result.Items;

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                search = Search,
                status = Status,
                sort = Sort,
                dir = Dir,
                page = p ?? page,
                pageSize = ps ?? effectivePageSize,
            })!,
        };

        var chips = new List<FilterChip>();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            chips.Add(new FilterChip(
                $"Поиск: «{Search}»",
                Url.Page("./Index", values: new { status = Status, sort = Sort, dir = Dir })!));
        }

        if (status is not null)
        {
            chips.Add(new FilterChip(
                $"Статус: {CustomerStatusLabels.Get(status.Value)}",
                Url.Page("./Index", values: new { search = Search, sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    public string BuildSortUrl(string key, string direction) => Url.Page("./Index", values: new
    {
        search = Search,
        status = Status,
        sort = key,
        dir = direction,
        page = 1,
        pageSize = PageSize,
    })!;

    private static CustomerStatus? ParseStatus(string? value) => value switch
    {
        "Active" => CustomerStatus.Active,
        "Blocked" => CustomerStatus.Blocked,
        "Archived" => CustomerStatus.Archived,
        _ => null,
    };

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
