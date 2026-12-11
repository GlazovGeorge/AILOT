using System.Net;
using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Sellers;

[ConsolePermission(ConsolePermissions.SellersView)]
public class IndexModel(ISellerAdminService sellerAdmin, IEmailSender emailSender, IOptionsSnapshot<SiteOptions> siteOptions)
    : PageModel
{
    public IReadOnlyList<SellerApplicationItem> Pending { get; private set; } = [];

    public IReadOnlyList<SellerApplicationItem> Approved { get; private set; } = [];

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Pending = await sellerAdmin.ListPendingAsync(cancellationToken);
        Approved = await sellerAdmin.ListApprovedAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        var brandName = siteOptions.Value.BrandName;
        var userId = CurrentUserId;
        var result = await sellerAdmin.ApproveAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        await ApplyDecisionAsync(
            result,
            $"Заявка одобрена — добро пожаловать на {brandName}",
            $"<p>Ваша заявка на площадке {WebUtility.HtmlEncode(brandName)} одобрена. Вы можете войти "
                + "в кабинет продавца той же учётной записью, которой регистрировались.</p>",
            "Заявка одобрена, но письмо продавцу не отправлено.",
            cancellationToken);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        var brandName = siteOptions.Value.BrandName;
        var userId = CurrentUserId;
        var result = await sellerAdmin.RejectAsync(id, userId, User.Identity?.Name ?? userId, cancellationToken);
        var reasonHtml = string.IsNullOrWhiteSpace(reason)
            ? string.Empty
            : $"<p>Причина: {WebUtility.HtmlEncode(reason)}</p>";
        await ApplyDecisionAsync(
            result,
            "Заявка отклонена",
            $"<p>Ваша заявка на площадке {WebUtility.HtmlEncode(brandName)} отклонена.</p>{reasonHtml}",
            "Заявка отклонена, но письмо продавцу не отправлено.",
            cancellationToken);
        return RedirectToPage();
    }

    private async Task ApplyDecisionAsync(
        SellerDecisionResult result, string subject, string bodyHtml, string emailFailureMessage,
        CancellationToken cancellationToken)
    {
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return;
        }

        if (result.NotifyEmail is null)
        {
            return;
        }

        var sent = await emailSender.SendAsync(result.NotifyEmail, subject, bodyHtml, cancellationToken);
        if (!sent)
        {
            ErrorMessage = emailFailureMessage;
        }
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
