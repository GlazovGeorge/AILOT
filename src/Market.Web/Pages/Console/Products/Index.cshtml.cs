using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Products;

[ConsolePermission(ConsolePermissions.ProductsView)]
public class IndexModel(
    IProductConsoleService productConsole, ISellerAdminService sellerAdmin, IProductAdminService productAdmin,
    IConsoleAccess consoleAccess)
    : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<ProductConsoleItem> Rows { get; private set; } = [];

    public IReadOnlyList<SellerConsoleItem> Sellers { get; private set; } = [];

    public IReadOnlyList<CategoryOption> Categories { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SellerId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Published { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Hidden { get; set; }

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
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.ProductsView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Sort ??= "name";
        Dir ??= "asc";
        Sellers = await sellerAdmin.ListAllAsync(cancellationToken);
        Categories = await productAdmin.ListCategoryOptionsAsync(cancellationToken);

        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var isActive = ParseBool(Published);
        var hiddenByOwner = ParseBool(Hidden);
        var filter = new ProductConsoleFilter(Search, SellerId, CategoryId, isActive, hiddenByOwner);

        var page = Math.Max(1, PageNumber);
        var result = await productConsole.ListAsync(filter, Sort, Dir, page, effectivePageSize, cancellationToken);
        Rows = result.Items;

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                search = Search,
                sellerId = SellerId,
                categoryId = CategoryId,
                published = Published,
                hidden = Hidden,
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
                Url.Page("./Index", values: new { sellerId = SellerId, categoryId = CategoryId, published = Published, hidden = Hidden, sort = Sort, dir = Dir })!));
        }

        if (SellerId is not null)
        {
            var sellerName = Sellers.FirstOrDefault(s => s.Id == SellerId)?.Name ?? $"#{SellerId}";
            chips.Add(new FilterChip(
                $"Продавец: {sellerName}",
                Url.Page("./Index", values: new { search = Search, categoryId = CategoryId, published = Published, hidden = Hidden, sort = Sort, dir = Dir })!));
        }

        if (CategoryId is not null)
        {
            var categoryName = Categories.FirstOrDefault(c => c.Id == CategoryId)?.Name ?? $"#{CategoryId}";
            chips.Add(new FilterChip(
                $"Категория: {categoryName}",
                Url.Page("./Index", values: new { search = Search, sellerId = SellerId, published = Published, hidden = Hidden, sort = Sort, dir = Dir })!));
        }

        if (isActive is not null)
        {
            chips.Add(new FilterChip(
                $"Публикация: {(isActive.Value ? "видим" : "скрыт продавцом")}",
                Url.Page("./Index", values: new { search = Search, sellerId = SellerId, categoryId = CategoryId, hidden = Hidden, sort = Sort, dir = Dir })!));
        }

        if (hiddenByOwner is not null)
        {
            chips.Add(new FilterChip(
                $"Скрыт владельцем: {(hiddenByOwner.Value ? "да" : "нет")}",
                Url.Page("./Index", values: new { search = Search, sellerId = SellerId, categoryId = CategoryId, published = Published, sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    public string BuildSortUrl(string key, string direction) => Url.Page("./Index", values: new
    {
        search = Search,
        sellerId = SellerId,
        categoryId = CategoryId,
        published = Published,
        hidden = Hidden,
        sort = key,
        dir = direction,
        page = 1,
        pageSize = PageSize,
    })!;

    private static bool? ParseBool(string? value) => value switch
    {
        "true" => true,
        "false" => false,
        _ => null,
    };

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
