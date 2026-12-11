using Market.Application;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class ConsoleAccessServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task HasAsync_OwnerRole_TrueForAnyKey()
    {
        var userId = await SeedUserWithIdentityRoleAsync(IdentityRoles.Owner);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.True(await service.HasAsync(userId, "some.unknown.key", CancellationToken.None));
    }

    [Fact]
    public async Task IsOwnerAsync_SellerRole_False()
    {
        var userId = await SeedUserWithIdentityRoleAsync(IdentityRoles.Seller);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.False(await service.IsOwnerAsync(userId, CancellationToken.None));
    }

    [Fact]
    public async Task HasAsync_AssignedRoleGrantsKey_True()
    {
        var userId = await SeedUserAsync();
        var roleId = await SeedConsoleRoleAsync([ConsolePermissions.OrdersView]);
        await AssignRoleAsync(userId, roleId);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.True(await service.HasAsync(userId, ConsolePermissions.OrdersView, CancellationToken.None));
    }

    [Fact]
    public async Task HasAsync_AssignedRoleWithoutKey_False()
    {
        var userId = await SeedUserAsync();
        var roleId = await SeedConsoleRoleAsync([ConsolePermissions.OrdersView]);
        await AssignRoleAsync(userId, roleId);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.False(await service.HasAsync(userId, ConsolePermissions.OrdersEdit, CancellationToken.None));
    }

    [Fact]
    public async Task HasAsync_NoAssignment_False()
    {
        var userId = await SeedUserAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.False(await service.HasAsync(userId, ConsolePermissions.OrdersView, CancellationToken.None));
    }

    [Fact]
    public async Task IsConsoleUserAsync_AssignedAnyRole_True()
    {
        var userId = await SeedUserAsync();
        var roleId = await SeedConsoleRoleAsync([ConsolePermissions.OrdersView]);
        await AssignRoleAsync(userId, roleId);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.True(await service.IsConsoleUserAsync(userId, CancellationToken.None));
    }

    [Fact]
    public async Task IsConsoleUserAsync_NoAssignmentNotOwner_False()
    {
        var userId = await SeedUserAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleAccessService(db);

        Assert.False(await service.IsConsoleUserAsync(userId, CancellationToken.None));
    }

    private static async Task<string> SeedUserAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var user = new ApplicationUser
        {
            UserName = $"access-test-{Guid.NewGuid():N}@example.test",
            Email = $"access-test-{Guid.NewGuid():N}@example.test",
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);
        return user.Id;
    }

    private static async Task<string> SeedUserWithIdentityRoleAsync(string roleName)
    {
        var userId = await SeedUserAsync();

        await using var db = TestDbContextFactory.Create();
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, CancellationToken.None);
        if (role is null)
        {
            role = new IdentityRole(roleName) { NormalizedName = roleName.ToUpperInvariant() };
            db.Roles.Add(role);
            await db.SaveChangesAsync(CancellationToken.None);
        }

        db.UserRoles.Add(new IdentityUserRole<string> { UserId = userId, RoleId = role.Id });
        await db.SaveChangesAsync(CancellationToken.None);
        return userId;
    }

    private static async Task<int> SeedConsoleRoleAsync(IReadOnlyList<string> permissionKeys)
    {
        await using var db = TestDbContextFactory.Create();
        var role = new ConsoleRole { Name = "Тест роль " + Guid.NewGuid().ToString("N"), IsProtected = false };
        db.ConsoleRoles.Add(role);
        await db.SaveChangesAsync(CancellationToken.None);

        foreach (var key in permissionKeys)
        {
            db.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = key });
        }

        await db.SaveChangesAsync(CancellationToken.None);
        return role.Id;
    }

    private static async Task AssignRoleAsync(string userId, int consoleRoleId)
    {
        await using var db = TestDbContextFactory.Create();
        db.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = userId, ConsoleRoleId = consoleRoleId });
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
