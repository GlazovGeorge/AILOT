using System.Security.Claims;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Identity;

/// <summary>
/// Роль <c>Seller</c> сама по себе не отличает <c>Pending</c>/<c>Blocked</c> от <c>Active</c> —
/// состояние продавца меняется чаще, чем клеймы cookie, поэтому проверяется в БД на каждый запрос.
/// </summary>
public sealed class ActiveSellerAuthorizationHandler(MarketDbContext db)
    : AuthorizationHandler<ActiveSellerRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ActiveSellerRequirement requirement)
    {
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
