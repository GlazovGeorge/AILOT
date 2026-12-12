using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Console.Developers;

/// <summary>
/// Удаление разработчика с подтверждением: действие необратимо и уносит учётную запись, поэтому
/// спрашиваем точное название. Отказ с понятным текстом (остались решения или заявки) — штатный
/// исход, а не ошибка: в этом случае профиль блокируют.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersManage)]
public class DeleteModel(ISellerAdminService sellerAdmin) : PageModel
{
    public string SellerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
        if (seller is null)
        {
            return NotFound();
        }

        Id = id;
        SellerName = seller.Name;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
        if (seller is null)
        {
            return NotFound();
        }

        Id = id;
        SellerName = seller.Name;

        if (!string.Equals(Confirmation, seller.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — удаление отклонено.";
            return Page();
        }

        var result = await sellerAdmin.DeleteAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        if (result.Outcome == SellerConsoleOperationOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != SellerConsoleOperationOutcome.Success)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
