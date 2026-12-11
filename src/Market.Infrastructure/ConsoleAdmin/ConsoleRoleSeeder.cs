using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Заводит защищённую роль команды консоли «Администратор» со всеми ключами из
/// <see cref="ConsolePermissions"/> — сид для будущей реализации <see cref="IConsoleAccess"/>,
/// не для заглушки (та пускает только владельца независимо от этой роли).
/// </summary>
public static class ConsoleRoleSeeder
{
    public const string AdministratorRoleName = "Администратор";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<MarketDbContext>();

        var role = await db.ConsoleRoles.FirstOrDefaultAsync(r => r.Name == AdministratorRoleName, cancellationToken);
        if (role is null)
        {
            role = new ConsoleRole { Name = AdministratorRoleName, IsProtected = true };
            db.ConsoleRoles.Add(role);
            await db.SaveChangesAsync(cancellationToken);
        }

        var existingKeys = await db.ConsoleRolePermissions
            .Where(p => p.ConsoleRoleId == role.Id)
            .Select(p => p.PermissionKey)
            .ToListAsync(cancellationToken);

        var missingKeys = ConsolePermissions.All.Except(existingKeys);
        foreach (var key in missingKeys)
        {
            db.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = key });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
