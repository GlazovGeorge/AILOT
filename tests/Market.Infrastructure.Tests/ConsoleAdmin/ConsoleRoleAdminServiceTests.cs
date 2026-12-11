using Market.Application;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.ConsoleAdmin;

public class ConsoleRoleAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task CreateAsync_ValidNameAndKeys_Succeeds()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var name = "Роль " + Guid.NewGuid().ToString("N");

        var result = await service.CreateAsync(name, [ConsolePermissions.OrdersView], CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.Equal([ConsolePermissions.OrdersView], details!.PermissionKeys);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ReturnsFailure()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var name = "Роль " + Guid.NewGuid().ToString("N");
        await service.CreateAsync(name, [], CancellationToken.None);

        var result = await service.CreateAsync(name, [], CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_UnknownKey_IsIgnoredNotStored()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var name = "Роль " + Guid.NewGuid().ToString("N");

        var result = await service.CreateAsync(name, ["not.a.real.key"], CancellationToken.None);

        var details = await service.GetAsync(result.CreatedId!.Value, CancellationToken.None);
        Assert.Empty(details!.PermissionKeys);
    }

    [Fact]
    public async Task ListAsync_ReportsPermissionAndPeopleCounts()
    {
        await using var setup = TestDbContextFactory.Create();
        var name = "Роль " + Guid.NewGuid().ToString("N");
        var role = new ConsoleRole { Name = name, IsProtected = false };
        setup.ConsoleRoles.Add(role);
        await setup.SaveChangesAsync(CancellationToken.None);
        setup.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = ConsolePermissions.OrdersView });
        setup.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = ConsolePermissions.OrdersEdit });
        var user = new Market.Infrastructure.Identity.ApplicationUser
        {
            UserName = $"role-list-{Guid.NewGuid():N}@example.test", Email = $"role-list-{Guid.NewGuid():N}@example.test",
        };
        setup.Users.Add(user);
        await setup.SaveChangesAsync(CancellationToken.None);
        setup.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = user.Id, ConsoleRoleId = role.Id });
        await setup.SaveChangesAsync(CancellationToken.None);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var rows = await service.ListAsync(CancellationToken.None);

        var item = rows.Single(r => r.Id == role.Id);
        Assert.Equal(2, item.PermissionCount);
        Assert.Equal(1, item.PeopleCount);
    }

    [Fact]
    public async Task UpdateAsync_ProtectedRoleRenamed_ReturnsFailure()
    {
        var roleId = await SeedProtectedRoleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var details = await service.GetAsync(roleId, CancellationToken.None);

        var result = await service.UpdateAsync(
            roleId, "Новое имя", [ConsolePermissions.TeamManage], details!.RowVersion, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_ProtectedRoleStrippedOfTeamManage_ReturnsFailure()
    {
        var roleId = await SeedProtectedRoleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var details = await service.GetAsync(roleId, CancellationToken.None);

        var result = await service.UpdateAsync(
            roleId, details!.Name, [ConsolePermissions.OrdersView], details.RowVersion, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateAsync_ValidChange_ReplacesPermissionSet()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var created = await service.CreateAsync(
            "Роль " + Guid.NewGuid().ToString("N"), [ConsolePermissions.OrdersView], CancellationToken.None);
        var before = await service.GetAsync(created.CreatedId!.Value, CancellationToken.None);

        var result = await service.UpdateAsync(
            created.CreatedId.Value, before!.Name, [ConsolePermissions.OrdersEdit], before.RowVersion, CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await service.GetAsync(created.CreatedId.Value, CancellationToken.None);
        Assert.Equal([ConsolePermissions.OrdersEdit], after!.PermissionKeys);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReturnsConflict()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var created = await service.CreateAsync("Роль " + Guid.NewGuid().ToString("N"), [], CancellationToken.None);
        var stale = (await service.GetAsync(created.CreatedId!.Value, CancellationToken.None))!.RowVersion;

        await using (var mutator = TestDbContextFactory.Create())
        {
            var role = await mutator.ConsoleRoles.FirstAsync(r => r.Id == created.CreatedId.Value, CancellationToken.None);
            role.Name += " (изменено)";
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        var result = await service.UpdateAsync(created.CreatedId.Value, "Опоздавшее имя", [], stale, CancellationToken.None);

        Assert.True(result.Conflict);
    }

    [Fact]
    public async Task DeleteAsync_ProtectedRole_ReturnsFailure()
    {
        var roleId = await SeedProtectedRoleAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);

        var result = await service.DeleteAsync(roleId, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task DeleteAsync_RoleWithAssignedPeople_ReturnsFailure()
    {
        await using var setup = TestDbContextFactory.Create();
        var role = new ConsoleRole { Name = "Роль " + Guid.NewGuid().ToString("N"), IsProtected = false };
        setup.ConsoleRoles.Add(role);
        await setup.SaveChangesAsync(CancellationToken.None);
        var user = new Market.Infrastructure.Identity.ApplicationUser
        {
            UserName = $"role-delete-{Guid.NewGuid():N}@example.test", Email = $"role-delete-{Guid.NewGuid():N}@example.test",
        };
        setup.Users.Add(user);
        await setup.SaveChangesAsync(CancellationToken.None);
        setup.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = user.Id, ConsoleRoleId = role.Id });
        await setup.SaveChangesAsync(CancellationToken.None);

        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);

        var result = await service.DeleteAsync(role.Id, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task DeleteAsync_UnassignedNonProtectedRole_Succeeds()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ConsoleRoleAdminService(db);
        var created = await service.CreateAsync("Роль " + Guid.NewGuid().ToString("N"), [], CancellationToken.None);

        var result = await service.DeleteAsync(created.CreatedId!.Value, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(await service.GetAsync(created.CreatedId.Value, CancellationToken.None));
    }

    private static async Task<int> SeedProtectedRoleAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var role = new ConsoleRole { Name = "Защищённая " + Guid.NewGuid().ToString("N"), IsProtected = true };
        db.ConsoleRoles.Add(role);
        await db.SaveChangesAsync(CancellationToken.None);
        db.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = ConsolePermissions.TeamManage });
        await db.SaveChangesAsync(CancellationToken.None);
        return role.Id;
    }
}
