using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Reports;

[ConsolePermission(ConsolePermissions.ReportsView)]
public class IndexModel(IBackgroundJobs backgroundJobs, ISellerQueries sellerQueries) : PageModel
{
    /// <summary>Типы отчётов, заведённые этой карточкой — список консоли показывает только их.</summary>
    private static readonly string[] ReportTypes = ["seller-summary-report", "completed-orders-report"];

    public Paged<BackgroundJobItem> Rows { get; private set; } = new([], 1, 1);

    public IReadOnlyList<SellerSummary> Sellers { get; private set; } = [];

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Sellers = await sellerQueries.GetActiveSellersAsync(cancellationToken);
        Rows = await backgroundJobs.ListByTypesAsync(ReportTypes, Math.Max(1, PageNumber), cancellationToken);
    }

    public async Task<IActionResult> OnPostRunAsync(
        string reportType, DateOnly dateFrom, DateOnly dateTo, int? sellerId, CancellationToken cancellationToken)
    {
        if (!ReportTypes.Contains(reportType))
        {
            return BadRequest();
        }

        if (dateTo < dateFrom)
        {
            ErrorMessage = "Дата «по» не может быть раньше даты «с».";
            return RedirectToPage("./Index");
        }

        var parameters = new ReportJobParameters(dateFrom, dateTo, sellerId);
        await backgroundJobs.EnqueueAsync(reportType, parameters, CurrentUserId, cancellationToken);
        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
