using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Companies;

[ConsolePermission(ConsolePermissions.CustomersView)]
public class IndexModel(ICustomerCompanyAdminService companyAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<CustomerCompanyAdminItem> Rows { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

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
        var page = Math.Max(1, PageNumber);
        var result = await companyAdmin.ListAsync(Search, Sort, Dir, page, effectivePageSize, cancellationToken);
        Rows = result.Items;

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                search = Search,
                sort = Sort,
                dir = Dir,
                page = p ?? page,
                pageSize = ps ?? effectivePageSize,
            })!,
        };

        var chips = new List<FilterChip>();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            chips.Add(new FilterChip($"Поиск: «{Search}»", Url.Page("./Index", values: new { sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    public string BuildSortUrl(string key, string direction) => Url.Page("./Index", values: new
    {
        search = Search,
        sort = key,
        dir = direction,
        page = 1,
        pageSize = PageSize,
    })!;

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
