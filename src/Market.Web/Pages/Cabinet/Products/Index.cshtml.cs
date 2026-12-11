using System.Security.Claims;
using Market.Application;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Cabinet.Products;

public class IndexModel(IProductAdminService productAdmin, IOptions<MediaOptions> mediaOptions) : PageModel
{
    public Paged<ProductAdminItem> Products { get; private set; } = new([], 1, 1);

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int? ConfirmDeleteId { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Products = await productAdmin.ListAsync(CurrentUserId, Search, PageNumber, cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await productAdmin.DeleteAsync(CurrentUserId, id, mediaOptions.Value.ImagesRoot, cancellationToken);
        if (result.Outcome == ProductOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductOperationOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { search = Search });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
