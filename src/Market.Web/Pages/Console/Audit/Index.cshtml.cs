using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Audit;

[ConsolePermission(ConsolePermissions.AuditView)]
public class IndexModel(IConsoleAuditQueries auditQueries, IConsoleAccess consoleAccess) : PageModel
{
    private const string ClearConfirmationWord = "ОЧИСТИТЬ";

    public IReadOnlyList<ConsoleAuditItem> Rows { get; private set; } = [];

    public IReadOnlyList<string> ObjectTypes { get; private set; } = [];

    public bool CanClear { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? UserName { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ObjectType { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? PageSize { get; set; }

    [BindProperty]
    public DateOnly? ClearBeforeDate { get; set; }

    [BindProperty]
    public string ClearConfirmation { get; set; } = string.Empty;

    public PagerViewModel Pager { get; private set; } = null!;

    public IReadOnlyList<FilterChip> Chips { get; private set; } = [];

    public string? ClearError { get; private set; }

    public string? ClearMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        CanClear = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.AuditClear, cancellationToken);
        ObjectTypes = await auditQueries.ListObjectTypesAsync(cancellationToken);
        await LoadAsync(cancellationToken);
    }

    [ConsolePermission(ConsolePermissions.AuditClear)]
    public async Task<IActionResult> OnPostClearAsync(CancellationToken cancellationToken)
    {
        CanClear = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.AuditClear, cancellationToken);
        ObjectTypes = await auditQueries.ListObjectTypesAsync(cancellationToken);

        if (ClearBeforeDate is null)
        {
            ClearError = "Укажите дату — очищаются записи строго старше неё.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (!string.Equals(ClearConfirmation, ClearConfirmationWord, StringComparison.Ordinal))
        {
            ClearError = $"Наберите слово подтверждения «{ClearConfirmationWord}» точно как оно есть.";
            await LoadAsync(cancellationToken);
            return Page();
        }

        var userId = CurrentUserId;
        var deletedCount = await auditQueries.ClearBeforeAsync(
            ClearBeforeDate.Value, userId, User.Identity?.Name ?? userId, cancellationToken);
        ClearMessage = $"Удалено записей: {deletedCount}.";
        await LoadAsync(cancellationToken);
        return Page();
    }

    public string BuildObjectUrl(string objectType, string? objectId)
    {
        if (objectId is null)
        {
            return string.Empty;
        }

        return objectType switch
        {
            "Product" => $"/console/products/{objectId}",
            "Customer" => $"/console/customers/edit/{objectId}",
            "CustomerCompany" => $"/console/companies/edit/{objectId}",
            "Order" => $"/console/orders/{objectId}",
            "Seller" => $"/console/sellers/all/{objectId}",
            "Category" => $"/console/categories/edit/{objectId}",
            _ => string.Empty,
        };
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var effectivePageSize = ConsolePageSizes.Normalize(PageSize);
        var filter = new ConsoleAuditFilter(UserName, ObjectType, DateFrom, DateTo);
        var page = Math.Max(1, PageNumber);
        var result = await auditQueries.ListAsync(filter, page, effectivePageSize, cancellationToken);
        Rows = result.Items;

        Pager = new PagerViewModel
        {
            Page = page,
            PageSize = effectivePageSize,
            TotalCount = result.TotalCount,
            BuildUrl = (p, ps) => Url.Page("./Index", values: new
            {
                userName = UserName,
                objectType = ObjectType,
                dateFrom = DateFrom,
                dateTo = DateTo,
                page = p ?? page,
                pageSize = ps ?? effectivePageSize,
            })!,
        };

        var chips = new List<FilterChip>();
        if (!string.IsNullOrWhiteSpace(UserName))
        {
            chips.Add(new FilterChip(
                $"Пользователь: «{UserName}»",
                Url.Page("./Index", values: new { objectType = ObjectType, dateFrom = DateFrom, dateTo = DateTo })!));
        }

        if (!string.IsNullOrWhiteSpace(ObjectType))
        {
            chips.Add(new FilterChip(
                $"Тип объекта: {ObjectType}",
                Url.Page("./Index", values: new { userName = UserName, dateFrom = DateFrom, dateTo = DateTo })!));
        }

        if (DateFrom is not null || DateTo is not null)
        {
            chips.Add(new FilterChip(
                $"Период: {DateFrom:dd.MM.yyyy} — {DateTo:dd.MM.yyyy}",
                Url.Page("./Index", values: new { userName = UserName, objectType = ObjectType })!));
        }

        Chips = chips;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
