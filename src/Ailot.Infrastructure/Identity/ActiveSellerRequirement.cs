using Microsoft.AspNetCore.Authorization;

namespace Ailot.Infrastructure.Identity;

/// <summary>Пропускает только продавца в состоянии <see cref="Ailot.Domain.SellerState.Active"/>.</summary>
public sealed class ActiveSellerRequirement : IAuthorizationRequirement
{
}
