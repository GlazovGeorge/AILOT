using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Developers;

/// <summary>
/// Раздел «Разработчики» консоли: все исполнители площадки одним списком — с поиском, фильтрами
/// состояния и проверки, сортировкой и постраничной разбивкой. Заявки на регистрацию не отдельный
/// экран: они приходят в этом же списке фильтром «Ожидает решения».
/// </summary>
[ConsolePermission(ConsolePermissions.SellersView)]
public class IndexModel(ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<SellerConsoleRow> Rows { get; private set; } = [];

    /// <summary>Счётчик заявок на рассмотрении — подсказка в шапке списка, не второй запрос за данными.</summary>
    public int PendingCount { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? State { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Verified { get; set; }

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
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.SellersView, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Sort ??= "name";
        Dir ??= "asc";

        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var parsedState = ParseState(State);
        var verified = ParseBool(Verified);
        var filter = new SellerConsoleFilter(Search, parsedState, verified);

        var page = Math.Max(1, PageNumber);
        var result = await sellerAdmin.ListPageAsync(filter, Sort, Dir, page, effectivePageSize, cancellationToken);
        Rows = result.Items;
        // Счётчик — все заявки в состоянии «Ожидает решения», включая заведённых без учётной
        // записи: иначе счётчик в шапке расходился бы с тем, что показывает фильтр того же списка.
        PendingCount = (await sellerAdmin.ListAllAsync(cancellationToken))
            .Count(seller => seller.State == SellerState.Pending);

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                search = Search,
                state = State,
                verified = Verified,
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
                Url.Page("./Index", values: new { state = State, verified = Verified, sort = Sort, dir = Dir })!));
        }

        if (parsedState is not null)
        {
            chips.Add(new FilterChip(
                $"Состояние: {SellerStateLabels.Get(parsedState.Value)}",
                Url.Page("./Index", values: new { search = Search, verified = Verified, sort = Sort, dir = Dir })!));
        }

        if (verified is not null)
        {
            chips.Add(new FilterChip(
                $"Проверка: {(verified.Value ? "проверен" : "не проверен")}",
                Url.Page("./Index", values: new { search = Search, state = State, sort = Sort, dir = Dir })!));
        }

        Chips = chips;
    }

    public string BuildSortUrl(string key, string direction) => Url.Page("./Index", values: new
    {
        search = Search,
        state = State,
        verified = Verified,
        sort = key,
        dir = direction,
        page = 1,
        pageSize = PageSize,
    })!;

    private static SellerState? ParseState(string? value) =>
        Enum.TryParse<SellerState>(value, out var state) ? state : null;

    private static bool? ParseBool(string? value) => value switch
    {
        "true" => true,
        "false" => false,
        _ => null,
    };

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
