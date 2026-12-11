using Microsoft.AspNetCore.Identity;

namespace Ailot.Infrastructure.Identity;

/// <summary>
/// Учётная запись входа. Продавец связан ровно с одной строкой <c>Sellers</c> (<see cref="Ailot.Domain.Seller.UserId"/>);
/// у владельца строки в <c>Sellers</c> нет вовсе — роль различает их (<c>Seller</c> / <c>Owner</c>).
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
}
