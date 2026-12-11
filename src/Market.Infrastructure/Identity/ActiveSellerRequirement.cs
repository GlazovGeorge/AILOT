using Microsoft.AspNetCore.Authorization;

namespace Market.Infrastructure.Identity;

/// <summary>Пропускает только продавца в состоянии <see cref="Market.Domain.SellerState.Active"/>.</summary>
public sealed class ActiveSellerRequirement : IAuthorizationRequirement
{
}
