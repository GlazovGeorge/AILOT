using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Ailot.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Ailot.Web.Pages.Console.Solutions;

/// <summary>
/// Удаление решения с подтверждением по названию. Решение, которое фигурирует в заявках,
/// удалить нельзя — сервис отвечает понятным отказом, и это штатный исход: карточку снимают
/// с витрины, история заявок остаётся.
/// </summary>
[ConsolePermission(ConsolePermissions.ProductsDelete)]
public class DeleteModel(
    IProductConsoleAdminService productConsoleAdmin, IOptionsSnapshot<MediaOptions> mediaOptions) : PageModel
{
    public int ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public int OrderCount { get; private set; }

    public int ImageCount { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var product = await productConsoleAdmin.GetAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        ProductId = id;
        ProductName = product.Name;
        OrderCount = product.OrderCount;
        ImageCount = product.ImageCount;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var product = await productConsoleAdmin.GetAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        ProductId = id;
        ProductName = product.Name;
        OrderCount = product.OrderCount;
        ImageCount = product.ImageCount;

        if (!string.Equals(Confirmation, product.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — удаление отклонено.";
            return Page();
        }

        var result = await productConsoleAdmin.DeleteAsync(
            id, mediaOptions.Value.ImagesRoot, CurrentUserId, ActingUserName, cancellationToken);

        if (result.Outcome == ProductConsoleAdminOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductConsoleAdminOutcome.Success)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
