using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Categories;

[ConsolePermission(ConsolePermissions.CategoriesEdit)]
public class NewModel(ICategoryAdminService categoryAdmin) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public IReadOnlyList<CategoryTreeBuilder.Node> ParentOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ParentOptions = CategoryTreeBuilder.Build(await categoryAdmin.ListAsync(cancellationToken));
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        ParentOptions = CategoryTreeBuilder.Build(await categoryAdmin.ListAsync(cancellationToken));

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await categoryAdmin.CreateAsync(
            Input.Name, Input.Slug ?? string.Empty, Input.DisplayOrder, Input.ParentId, userId, actingUserName,
            cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        // «Сохранить» остаётся на созданной записи (карточка редактирования), «Сохранить и закрыть» —
        // в список; контракт карточки консоли одинаков для новой и существующей записи.
        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;

        public string? Slug { get; set; }

        public int DisplayOrder { get; set; }

        public int? ParentId { get; set; }
    }
}
