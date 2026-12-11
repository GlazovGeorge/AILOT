using System.Net;
using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Sellers;

[ConsolePermission(ConsolePermissions.SellersBlock)]
public class UnblockModel(ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess, IEmailSender emailSender, IOptionsSnapshot<SiteOptions> siteOptions)
    : PageModel
{
    public string SellerName { get; private set; } = string.Empty;

    public int Id { get; private set; }

    [BindProperty]
    public string? Reason { get; set; }

    [BindProperty]
    public string Confirmation { get; set; } = string.Empty;

    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SellersBlock, cancellationToken))
        {
            return Forbid();
        }

        var seller = await sellerAdmin.GetDetailsAsync(id, cancellationToken);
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
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
        if (!await consoleAccess.HasAsync(userId, ConsolePermissions.SellersBlock, cancellationToken))
        {
            return Forbid();
        }

        var seller = await sellerAdmin.GetDetailsAsync(id, cancellationToken);
        if (seller is null)
        {
            return NotFound();
        }

        Id = id;
        SellerName = seller.Name;

        if (!string.Equals(Confirmation, seller.Name, StringComparison.Ordinal))
        {
            Error = "Введённое название не совпадает — разблокировка отклонена.";
            return Page();
        }

        var actingUserName = User.Identity?.Name ?? userId;
        var result = await sellerAdmin.UnblockAsync(id, Reason, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Error = string.Join(" ", result.Errors);
            return Page();
        }

        if (result.NotifyEmail is not null)
        {
            var brandName = siteOptions.Value.BrandName;
            await emailSender.SendAsync(
                result.NotifyEmail, "Доступ к площадке восстановлен",
                $"<p>Ваш профиль на площадке {WebUtility.HtmlEncode(brandName)} снова активен.</p>",
                cancellationToken);
        }

        return RedirectToPage("./Details", new { id });
    }
}
