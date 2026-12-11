using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Categories;

[ConsolePermission(ConsolePermissions.CategoriesEdit)]
public class DeleteModel(ICategoryAdminService categoryAdmin) : PageModel
{
    public string CategoryName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryAdmin.GetAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        Id = id;
        CategoryName = category.Name;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var category = await categoryAdmin.GetAsync(id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        Id = id;
        CategoryName = category.Name;

        if (!string.Equals(Confirmation, category.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — удаление отклонено.";
            return Page();
        }

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await categoryAdmin.DeleteAsync(id, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
