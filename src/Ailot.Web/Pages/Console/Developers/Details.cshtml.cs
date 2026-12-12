using System.Net;
using System.Security.Claims;
using Ailot.Application;
using Ailot.Web.ConsoleShell;
using Ailot.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Ailot.Web.Pages.Console.Developers;

/// <summary>
/// Карточка разработчика — единый экран обо всём, что консоль знает про исполнителя: профиль,
/// состояние регистрации и проверки, показатели работы, его решения и последние заявки. Действия
/// над состоянием (одобрить/отклонить/заблокировать/разблокировать, проверить/снять проверку)
/// собраны здесь же; письма уходят тем же путём, что и раньше — со страницы заявок.
/// </summary>
[ConsolePermission(ConsolePermissions.SellersView)]
public class DetailsModel(
    ISellerAdminService sellerAdmin, IConsoleAccess consoleAccess, IEmailSender emailSender,
    IOptionsSnapshot<SiteOptions> siteOptions) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    /// <summary>Право менять состояние: при нём показываются формы действий и ссылки правки/удаления.</summary>
    public bool CanManage { get; private set; }

    /// <summary>Право заводить карточки решений — ссылка «создать решение» в блоке решений.</summary>
    public bool CanCreateSolution { get; private set; }

    public SellerConsoleProfile? Seller { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [TempData]
    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        HasAccess = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.SellersView, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        CanManage = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.SellersManage, cancellationToken);
        CanCreateSolution = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.ProductsEdit, cancellationToken);
        Seller = await sellerAdmin.GetProfileAsync(id, cancellationToken);
        return Seller is null ? NotFound() : Page();
    }

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken cancellationToken)
    {
        if (!await EnsureCanManageAsync(cancellationToken))
        {
            return Forbid();
        }

        var brandName = WebUtility.HtmlEncode(siteOptions.Value.BrandName);
        var result = await sellerAdmin.ApproveAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        await NotifyDecisionAsync(
            result,
            "Заявка одобрена — добро пожаловать",
            $"<p>Ваша заявка на площадке {brandName} одобрена. Вы можете войти в кабинет продавца "
                + "той же учётной записью, которой регистрировались.</p>",
            "Заявка одобрена, но письмо разработчику не отправлено.",
            "Заявка одобрена.",
            cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostRejectAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (!await EnsureCanManageAsync(cancellationToken))
        {
            return Forbid();
        }

        var brandName = WebUtility.HtmlEncode(siteOptions.Value.BrandName);
        var reasonHtml = string.IsNullOrWhiteSpace(reason)
            ? string.Empty
            : $"<p>Причина: {WebUtility.HtmlEncode(reason)}</p>";
        var result = await sellerAdmin.RejectAsync(id, CurrentUserId, ActingUserName, cancellationToken);
        await NotifyDecisionAsync(
            result,
            "Заявка отклонена",
            $"<p>Ваша заявка на площадке {brandName} отклонена.</p>{reasonHtml}",
            "Заявка отклонена, но письмо разработчику не отправлено.",
            "Заявка отклонена.",
            cancellationToken);
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostBlockAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (!await EnsureCanManageAsync(cancellationToken))
        {
            return Forbid();
        }

        var brandName = WebUtility.HtmlEncode(siteOptions.Value.BrandName);
        var result = await sellerAdmin.BlockAsync(
            id, reason ?? string.Empty, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage("./Details", new { id });
        }

        if (result.NotifyEmail is not null)
        {
            var reasonHtml = $"<p>Причина: {WebUtility.HtmlEncode(reason)}</p>";
            await SendAsync(
                result.NotifyEmail,
                "Доступ к площадке приостановлен",
                $"<p>Ваш профиль на площадке {brandName} заблокирован.</p>{reasonHtml}",
                "Профиль заблокирован, но письмо разработчику не отправлено.",
                cancellationToken);
        }

        SuccessMessage = "Разработчик заблокирован.";
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostUnblockAsync(int id, string? reason, CancellationToken cancellationToken)
    {
        if (!await EnsureCanManageAsync(cancellationToken))
        {
            return Forbid();
        }

        var brandName = WebUtility.HtmlEncode(siteOptions.Value.BrandName);
        var result = await sellerAdmin.UnblockAsync(id, reason, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return RedirectToPage("./Details", new { id });
        }

        if (result.NotifyEmail is not null)
        {
            await SendAsync(
                result.NotifyEmail,
                "Доступ к площадке восстановлен",
                $"<p>Ваш профиль на площадке {brandName} снова активен.</p>",
                "Профиль разблокирован, но письмо разработчику не отправлено.",
                cancellationToken);
        }

        SuccessMessage = "Разработчик разблокирован.";
        return RedirectToPage("./Details", new { id });
    }

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostVerifyAsync(int id, CancellationToken cancellationToken) =>
        await SetVerifiedAsync(id, verified: true, cancellationToken);

    [ConsolePermission(ConsolePermissions.SellersManage)]
    public async Task<IActionResult> OnPostUnverifyAsync(int id, CancellationToken cancellationToken) =>
        await SetVerifiedAsync(id, verified: false, cancellationToken);

    private async Task<IActionResult> SetVerifiedAsync(int id, bool verified, CancellationToken cancellationToken)
    {
        if (!await EnsureCanManageAsync(cancellationToken))
        {
            return Forbid();
        }

        var result = await sellerAdmin.SetVerifiedAsync(
            id, verified, CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }
        else
        {
            SuccessMessage = verified ? "Отметка проверки поставлена." : "Отметка проверки снята.";
        }

        return RedirectToPage("./Details", new { id });
    }

    /// <summary>
    /// Общий путь решений по заявке: отказ сервиса — в сообщение об ошибке, иначе письмо
    /// (если у продавца есть учётная запись) и подтверждение на экране.
    /// </summary>
    private async Task NotifyDecisionAsync(
        SellerDecisionResult result, string subject, string bodyHtml, string emailFailureMessage,
        string successMessage, CancellationToken cancellationToken)
    {
        if (!result.Succeeded)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            return;
        }

        SuccessMessage = successMessage;
        if (result.NotifyEmail is null)
        {
            return;
        }

        await SendAsync(result.NotifyEmail, subject, bodyHtml, emailFailureMessage, cancellationToken);
    }

    private async Task SendAsync(
        string email, string subject, string bodyHtml, string failureMessage, CancellationToken cancellationToken)
    {
        var sent = await emailSender.SendAsync(email, subject, bodyHtml, cancellationToken);
        if (!sent)
        {
            ErrorMessage = failureMessage;
        }
    }

    private async Task<bool> EnsureCanManageAsync(CancellationToken cancellationToken) =>
        await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.SellersManage, cancellationToken);

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;
}
