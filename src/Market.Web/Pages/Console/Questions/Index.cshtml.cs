using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Questions;

[ConsolePermission(ConsolePermissions.QuestionsDelete)]
public class IndexModel(IProductQuestionService questions, IConsoleAccess consoleAccess) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public Paged<ProductQuestionConsoleItem> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        HasAccess = await consoleAccess.HasAsync(userId, ConsolePermissions.QuestionsDelete, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        Rows = await questions.ListForConsoleAsync(Math.Max(1, PageNumber), cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.QuestionsDelete, cancellationToken))
        {
            return Forbid();
        }

        var result = await questions.DeleteAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        if (result.Outcome == ProductQuestionOutcome.NotFound)
        {
            ErrorMessage = "Вопрос не найден — возможно, его уже удалили.";
        }

        return RedirectToPage("./Index", new { page = PageNumber });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
