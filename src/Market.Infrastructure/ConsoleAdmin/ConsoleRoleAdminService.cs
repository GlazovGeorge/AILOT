using Market.Application;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.ConsoleAdmin;

/// <inheritdoc cref="IConsoleRoleAdminService"/>
internal sealed class ConsoleRoleAdminService(MarketDbContext db) : IConsoleRoleAdminService
{
    public async Task<IReadOnlyList<ConsoleRoleAdminItem>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await db.ConsoleRoles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.IsProtected,
                PermissionCount = db.ConsoleRolePermissions.Count(p => p.ConsoleRoleId == r.Id),
                PeopleCount = db.ConsoleRoleAssignments.Count(a => a.ConsoleRoleId == r.Id),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new ConsoleRoleAdminItem(r.Id, r.Name, r.IsProtected, r.PermissionCount, r.PeopleCount))
            .ToList();
    }

    public async Task<ConsoleRoleAdminDetails?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var found = await db.ConsoleRoles.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new { Role = r, RowVersion = EF.Property<uint>(r, "xmin") })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var keys = await db.ConsoleRolePermissions.AsNoTracking()
            .Where(p => p.ConsoleRoleId == id)
            .Select(p => p.PermissionKey)
            .ToListAsync(cancellationToken);

        return new ConsoleRoleAdminDetails(found.Role.Id, found.Role.Name, found.Role.IsProtected, keys, found.RowVersion);
    }

    public async Task<ConsoleRoleOperationResult> CreateAsync(
        string name, IReadOnlyList<string> permissionKeys, CancellationToken cancellationToken)
    {
        var trimmedName = name.Trim();
        if (trimmedName.Length == 0)
        {
            return ConsoleRoleOperationResult.Failure("Название роли не может быть пустым.");
        }

        if (await db.ConsoleRoles.AsNoTracking().AnyAsync(r => r.Name == trimmedName, cancellationToken))
        {
            return ConsoleRoleOperationResult.Failure($"Роль «{trimmedName}» уже существует.");
        }

        var role = new ConsoleRole { Name = trimmedName, IsProtected = false };
        db.ConsoleRoles.Add(role);
        await db.SaveChangesAsync(cancellationToken);

        foreach (var key in ValidKeys(permissionKeys))
        {
            db.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = role.Id, PermissionKey = key });
        }

        await db.SaveChangesAsync(cancellationToken);
        return ConsoleRoleOperationResult.CreatedResult(role.Id);
    }

    public async Task<ConsoleRoleOperationResult> UpdateAsync(
        int id, string name, IReadOnlyList<string> permissionKeys, uint rowVersion, CancellationToken cancellationToken)
    {
        var role = await db.ConsoleRoles.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (role is null)
        {
            return ConsoleRoleOperationResult.NotFound();
        }

        var trimmedName = name.Trim();
        if (trimmedName.Length == 0)
        {
            return ConsoleRoleOperationResult.Failure("Название роли не может быть пустым.");
        }

        if (role.IsProtected && trimmedName != role.Name)
        {
            return ConsoleRoleOperationResult.Failure("Защищённую роль нельзя переименовать.");
        }

        if (await db.ConsoleRoles.AsNoTracking().AnyAsync(r => r.Id != id && r.Name == trimmedName, cancellationToken))
        {
            return ConsoleRoleOperationResult.Failure($"Роль «{trimmedName}» уже существует.");
        }

        var keys = ValidKeys(permissionKeys).ToHashSet();
        if (role.IsProtected && !keys.Contains(ConsolePermissions.TeamManage))
        {
            return ConsoleRoleOperationResult.Failure("Защищённую роль нельзя лишить права «Команда и права».");
        }

        db.Entry(role).Property<uint>("xmin").OriginalValue = rowVersion;
        role.Name = trimmedName;

        var existing = await db.ConsoleRolePermissions.Where(p => p.ConsoleRoleId == id).ToListAsync(cancellationToken);
        db.ConsoleRolePermissions.RemoveRange(existing.Where(p => !keys.Contains(p.PermissionKey)));
        var existingKeys = existing.Select(p => p.PermissionKey).ToHashSet();
        foreach (var key in keys.Where(k => !existingKeys.Contains(k)))
        {
            db.ConsoleRolePermissions.Add(new ConsoleRolePermission { ConsoleRoleId = id, PermissionKey = key });
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(role).State = EntityState.Detached;
            return ConsoleRoleOperationResult.ConflictResult();
        }

        return ConsoleRoleOperationResult.Success();
    }

    public async Task<ConsoleRoleOperationResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var role = await db.ConsoleRoles.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (role is null)
        {
            return ConsoleRoleOperationResult.NotFound();
        }

        if (role.IsProtected)
        {
            return ConsoleRoleOperationResult.Failure("Защищённую роль нельзя удалить.");
        }

        var peopleCount = await db.ConsoleRoleAssignments.CountAsync(a => a.ConsoleRoleId == id, cancellationToken);
        if (peopleCount > 0)
        {
            return ConsoleRoleOperationResult.Failure(
                $"Роль назначена {peopleCount} сотрудник(ам) — сначала переназначьте их на другую роль.");
        }

        db.ConsoleRoles.Remove(role);
        await db.SaveChangesAsync(cancellationToken);
        return ConsoleRoleOperationResult.Success();
    }

    // Форма может прислать что угодно (ручной POST мимо разметки) — ключ должен быть из
    // объявленного каталога, иначе матрица прав молча получила бы несуществующее право.
    private static IEnumerable<string> ValidKeys(IReadOnlyList<string> permissionKeys) =>
        permissionKeys.Distinct().Where(k => ConsolePermissions.All.Contains(k));
}
