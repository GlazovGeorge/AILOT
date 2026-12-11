using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.Pages.Console.Pages;

[ConsolePermission(ConsolePermissions.PagesEdit)]
public class NewModel(IInfoPageAdminService infoPageAdmin, IConsoleAccess consoleAccess) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.PagesEdit, cancellationToken))
        {
            return Forbid();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        if (!await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.PagesEdit, cancellationToken))
        {
            return Forbid();
        }

        var result = await infoPageAdmin.CreateAsync(
            Input.Title ?? string.Empty, Input.Slug ?? string.Empty, Input.Content ?? string.Empty, Input.IsActive,
            cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    // Nullable по всем строковым полям, не только по необязательным — ошибка «поле обязательно»
    // от неявного MVC-требования звучит хуже, чем сообщение самого сервиса
    // («Заголовок страницы не может быть пустым.»), и не должна опередить его молчаливым провалом.
    public sealed class InputModel
    {
        public string? Title { get; set; }

        public string? Slug { get; set; }

        public string? Content { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
