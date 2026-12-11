using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Categories;

[ConsolePermission(ConsolePermissions.CategoriesEdit)]
public class IndexModel(ICategoryAdminService categoryAdmin) : PageModel
{
    /// <summary>Дерево целиком — показан, пока нет поиска (сортировка/страницы теряют смысл для дерева).</summary>
    public IReadOnlyList<CategoryTreeBuilder.Node> Tree { get; private set; } = [];

    /// <summary>Плоский отфильтрованный список — показан вместо дерева, пока активен поиск.</summary>
    public IReadOnlyList<CategoryAdminItem> FilteredFlat { get; private set; } = [];

    public bool IsSearching => !string.IsNullOrWhiteSpace(Q);

    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var all = await categoryAdmin.ListAsync(cancellationToken);

        if (IsSearching)
        {
            FilteredFlat = all
                .Where(c => c.Name.Contains(Q!, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        else
        {
            Tree = CategoryTreeBuilder.Build(all);
        }
    }

    public async Task<IActionResult> OnPostDeactivateAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var result = await categoryAdmin.DeactivateAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { Q });
    }

    public async Task<IActionResult> OnPostActivateAsync(int id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var result = await categoryAdmin.ActivateAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { Q });
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int id, CancellationToken cancellationToken)
    {
        var result = await categoryAdmin.MoveUpAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { Q });
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int id, CancellationToken cancellationToken)
    {
        var result = await categoryAdmin.MoveDownAsync(id, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { Q });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
