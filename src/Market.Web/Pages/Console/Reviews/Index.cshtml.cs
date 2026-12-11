using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Reviews;

[ConsolePermission(ConsolePermissions.ReviewsModerate)]
public class IndexModel(IReviewService reviews, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public Paged<ReviewConsoleItem> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true)]
    public ReviewStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.ReviewsModerate, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Rows = await reviews.ListForConsoleAsync(Status, Math.Max(1, PageNumber), cancellationToken);
    }

    public async Task<IActionResult> OnPostPublishAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ReviewsModerate, cancellationToken))
        {
            return Forbid();
        }

        var succeeded = await reviews.PublishAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        if (!succeeded)
        {
            ErrorMessage = "Отзыв не найден — возможно, его уже изменили.";
        }

        // Явное имя страницы — "page" в объекте маршрута иначе перекрывает служебное значение
        // Razor Pages с тем же именем (оно хранит путь текущей страницы), и редирект падает.
        return RedirectToPage("./Index", new { Status, page = PageNumber });
    }

    public async Task<IActionResult> OnPostHideAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.ReviewsModerate, cancellationToken))
        {
            return Forbid();
        }

        var succeeded = await reviews.HideAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        if (!succeeded)
        {
            ErrorMessage = "Отзыв не найден — возможно, его уже изменили.";
        }

        // Явное имя страницы — "page" в объекте маршрута иначе перекрывает служебное значение
        // Razor Pages с тем же именем (оно хранит путь текущей страницы), и редирект падает.
        return RedirectToPage("./Index", new { Status, page = PageNumber });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
