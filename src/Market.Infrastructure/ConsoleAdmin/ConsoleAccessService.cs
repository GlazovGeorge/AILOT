using Market.Application;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.ConsoleAdmin;

/// <summary>
/// Настоящая проверка прав команды: владелец (роль Identity <c>Owner</c>) — истина для любого
/// ключа; иначе — назначенная <see cref="ConsoleRoleAssignment"/> роль и её
/// <see cref="ConsoleRolePermission"/>. Кэш на время запроса — сервис регистрируется Scoped,
/// набор ключей роли и признак владельца читаются из БД не больше одного раза за запрос.
/// </summary>
internal sealed class ConsoleAccessService(MarketDbContext db) : IConsoleAccess
{
    private bool? _isOwner;
    private IReadOnlySet<string>? _permissionKeys;
    private string? _cachedUserId;

    public async Task<bool> HasAsync(string userId, string permissionKey, CancellationToken cancellationToken)
    {
        if (await IsOwnerAsync(userId, cancellationToken))
        {
            return true;
        }

        var keys = await LoadPermissionKeysAsync(userId, cancellationToken);
        return keys.Contains(permissionKey);
    }

    public async Task<bool> IsOwnerAsync(string userId, CancellationToken cancellationToken)
    {
        EnsureSameUser(userId);
        _isOwner ??= await (
            from userRole in db.UserRoles
            join role in db.Roles on userRole.RoleId equals role.Id
            where userRole.UserId == userId && role.Name == IdentityRoles.Owner
            select userRole).AnyAsync(cancellationToken);

        return _isOwner.Value;
    }

    public async Task<bool> IsConsoleUserAsync(string userId, CancellationToken cancellationToken)
    {
        if (await IsOwnerAsync(userId, cancellationToken))
        {
            return true;
        }

        return await db.ConsoleRoleAssignments.AnyAsync(a => a.UserId == userId, cancellationToken);
    }

    public async Task<string> GetRoleNameAsync(string userId, CancellationToken cancellationToken)
    {
        if (await IsOwnerAsync(userId, cancellationToken))
        {
            return "Владелец";
        }

        var assignment = await db.ConsoleRoleAssignments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (assignment is null)
        {
            return "—";
        }

        return await db.ConsoleRoles.AsNoTracking()
            .Where(r => r.Id == assignment.ConsoleRoleId)
            .Select(r => r.Name)
            .FirstOrDefaultAsync(cancellationToken) ?? "—";
    }

    private async Task<IReadOnlySet<string>> LoadPermissionKeysAsync(string userId, CancellationToken cancellationToken)
    {
        EnsureSameUser(userId);
        if (_permissionKeys is not null)
        {
            return _permissionKeys;
        }

        var keys = await (
            from assignment in db.ConsoleRoleAssignments
            join permission in db.ConsoleRolePermissions on assignment.ConsoleRoleId equals permission.ConsoleRoleId
            where assignment.UserId == userId
            select permission.PermissionKey).ToListAsync(cancellationToken);

        _permissionKeys = keys.ToHashSet();
        return _permissionKeys;
    }

    // Сервис Scoped — один на запрос, но конструируется на первый запрошенный userId; второй
    // вызов с другим userId в том же экземпляре означал бы кэш для чужой учётной записи.
    // На практике за один HTTP-запрос userId один (текущий пользователь), проверка — от ошибки
    // использования, не рабочий сценарий.
    private void EnsureSameUser(string userId)
    {
        _cachedUserId ??= userId;
        if (_cachedUserId != userId)
        {
            throw new InvalidOperationException(
                "ConsoleAccessService кэширует права на один userId за время запроса — второй userId в том же экземпляре не ожидается.");
        }
    }
}
