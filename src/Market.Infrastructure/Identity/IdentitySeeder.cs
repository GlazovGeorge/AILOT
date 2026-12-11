using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Identity;

/// <summary>
/// Заводит роли <c>Seller</c>/<c>Owner</c>/<c>Buyer</c> и, если задана конфигурация, единственную
/// учётную запись владельца. Регистрацией продавцов и покупателей не занимается — это отдельные
/// задачи.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { IdentityRoles.Seller, IdentityRoles.Owner, IdentityRoles.Buyer })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var logger = services.GetRequiredService<ILogger<ApplicationUser>>();
        var bootstrap = services.GetRequiredService<IOptions<OwnerBootstrapOptions>>().Value;
        if (string.IsNullOrWhiteSpace(bootstrap.Email) || string.IsNullOrWhiteSpace(bootstrap.Password))
        {
            logger.LogWarning(
                "Учётная запись владельца не задана конфигурацией (OwnerBootstrap:Email/Password) — вход владельца недоступен.");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(bootstrap.Email) is not null)
        {
            return;
        }

        var owner = new ApplicationUser
        {
            UserName = bootstrap.Email,
            Email = bootstrap.Email,
            EmailConfirmed = true,
        };

        var created = await userManager.CreateAsync(owner, bootstrap.Password);
        if (!created.Succeeded)
        {
            logger.LogWarning(
                "Не удалось создать учётную запись владельца: {Errors}",
                string.Join("; ", created.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(owner, IdentityRoles.Owner);
    }
}
