using System.Security.Claims;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Identity;

/// <summary>
/// Роль <c>Seller</c> сама по себе не отличает <c>Pending</c>/<c>Blocked</c> от <c>Active</c> —
/// состояние продавца меняется чаще, чем клеймы cookie, поэтому проверяется в БД на каждый запрос.
/// </summary>
public sealed class ActiveSellerAuthorizationHandler(AilotDbContext db)
    : AuthorizationHandler<ActiveSellerRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ActiveSellerRequirement requirement)
    {
        // Владелец площадки видит кабинет исполнителя для проверки экранов: он не продавец,
        // но должен иметь доступ к тем же разделам кабинета.
        if (context.User.IsInRole(IdentityRoles.Owner))
        {
            context.Succeed(requirement);
            return;
        }

        if (!context.User.IsInRole(IdentityRoles.Seller))
        {
            return;
        }

        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId is null)
        {
            return;
        }

        var isActive = await db.Sellers.AsNoTracking()
            .AnyAsync(s => s.UserId == userId && s.State == SellerState.Active);
        if (isActive)
        {
            context.Succeed(requirement);
        }
    }
}
