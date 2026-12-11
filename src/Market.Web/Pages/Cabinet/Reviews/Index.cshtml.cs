using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Cabinet.Reviews;

public class IndexModel(IReviewService reviews) : PageModel
{
    public Paged<ReviewConsoleItem> Rows { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Rows = await reviews.ListForSellerAsync(CurrentUserId, Math.Max(1, PageNumber), cancellationToken);
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
