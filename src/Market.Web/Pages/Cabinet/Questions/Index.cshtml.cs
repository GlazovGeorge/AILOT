using System.Security.Claims;
using Market.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Questions;

public class IndexModel(IProductQuestionService questions) : PageModel
{
    public Paged<ProductQuestionSellerItem> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await questions.ListForSellerAsync(CurrentUserId, Math.Max(1, PageNumber), cancellationToken);
    }

    public async Task<IActionResult> OnPostAnswerAsync(int questionId, string answer, CancellationToken cancellationToken)
    {
        var result = await questions.AnswerAsync(CurrentUserId, questionId, answer, cancellationToken);
        if (result.Outcome == ProductQuestionOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductQuestionOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        // Явное имя страницы — "page" в объекте маршрута иначе перекрывает служебное значение
        // Razor Pages с тем же именем (оно хранит путь текущей страницы), и редирект падает
        // (тот же приём, что Console/Reviews/Index.cshtml.cs).
        return RedirectToPage("./Index", new { page = PageNumber });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
