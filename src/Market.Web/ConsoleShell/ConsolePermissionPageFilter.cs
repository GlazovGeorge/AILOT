using System.Reflection;
using System.Security.Claims;
using Market.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Market.Web.ConsoleShell;

/// <summary>
/// Единственный настоящий контроль доступа к <c>/console/*</c> — папка в <c>Program.cs</c>
/// требует только вход, право проверяет этот фильтр по <see cref="ConsolePermissionAttribute"/>
/// на обработчике (метод важнее класса — например, у <c>OnPostHideAsync</c> своё, более узкое
/// право) или на классе страницы. Атрибута нет — маршрут открыт только владельцу (fail-closed):
/// сложить два условия «AuthorizeFolder + AuthorizePage» так, как обычно делают в ASP.NET Core,
/// здесь не выйдет — конвенции авторизации объединяются через «И», а не «более узкое побеждает»,
/// это бы заперло сотрудников с верным правом наравне с теми, у кого его нет.
/// </summary>
public sealed class ConsolePermissionPageFilter(IConsoleAccess consoleAccess) : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var path = context.HttpContext.Request.Path;
        if (!path.StartsWithSegments("/console", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var user = context.HttpContext.User;
        var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
        {
            context.Result = new ChallengeResult();
            return;
        }

        // Временный пароль первичен — сотрудник с ним не пользуется консолью, пока не сменит
        // пароль, чем бы он ни воспользовался (кроме самой страницы смены).
        if (user.HasClaim(c => c.Type == IConsoleEmployeeAdminService.MustChangePasswordClaimType)
            && !path.StartsWithSegments("/console/change-password", StringComparison.OrdinalIgnoreCase))
        {
            context.Result = new RedirectResult("/console/change-password");
            return;
        }

        var pageType = context.HandlerInstance.GetType();
        var methodInfo = context.HandlerMethod?.MethodInfo;

        var permissionAttribute = methodInfo?.GetCustomAttribute<ConsolePermissionAttribute>()
            ?? pageType.GetCustomAttribute<ConsolePermissionAttribute>();
        var isConsoleUserOnly = methodInfo?.GetCustomAttribute<ConsoleUserOnlyAttribute>() is not null
            || pageType.GetCustomAttribute<ConsoleUserOnlyAttribute>() is not null;

        var cancellationToken = context.HttpContext.RequestAborted;
        var allowed = permissionAttribute is not null
            ? await consoleAccess.HasAsync(userId, permissionAttribute.PermissionKey, cancellationToken)
            : isConsoleUserOnly
                ? await consoleAccess.IsConsoleUserAsync(userId, cancellationToken)
                : await consoleAccess.IsOwnerAsync(userId, cancellationToken);

        if (!allowed)
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}
