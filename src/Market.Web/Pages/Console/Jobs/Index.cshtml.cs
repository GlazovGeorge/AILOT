using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Jobs;

[ConsolePermission(ConsolePermissions.JobsRetry)]
public class IndexModel(IBackgroundJobs backgroundJobs) : PageModel
{
    public Paged<BackgroundJobItem> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await backgroundJobs.ListAsync(Math.Max(1, PageNumber), cancellationToken);
    }

    // Пробная операция для приёмки очереди — единственный обработчик, заведённый этой карточкой;
    // настоящие обработчики ставят задачу своими экранами, не отсюда.
    public async Task<IActionResult> OnPostRunNoopAsync(CancellationToken cancellationToken)
    {
        await backgroundJobs.EnqueueAsync("noop", new { }, CurrentUserId, cancellationToken);
        return RedirectToPage("./Index");
    }

    public async Task<IActionResult> OnPostRetryAsync(int id, CancellationToken cancellationToken)
    {
        var requeued = await backgroundJobs.RetryAsync(id, CurrentUserId, cancellationToken);
        if (!requeued)
        {
            ErrorMessage = "Операцию нельзя повторить — она не найдена или ещё не завершилась ошибкой.";
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
