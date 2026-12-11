using System.Security.Cryptography;
using Market.Application;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.ConsoleAdmin;

/// <inheritdoc cref="IConsoleEmployeeAdminService"/>
internal sealed class ConsoleEmployeeAdminService(MarketDbContext db, UserManager<ApplicationUser> userManager)
    : IConsoleEmployeeAdminService
{
    public async Task<IReadOnlyList<ConsoleEmployeeItem>> ListAsync(CancellationToken cancellationToken)
    {
        var nonEmployeeUserIds = await NonEmployeeUserIdsAsync(cancellationToken);

        var rows = await (
            from user in db.Users.AsNoTracking()
            where !nonEmployeeUserIds.Contains(user.Id)
            join assignment in db.ConsoleRoleAssignments.AsNoTracking() on user.Id equals assignment.UserId into assignments
            from assignment in assignments.DefaultIfEmpty()
            join role in db.ConsoleRoles.AsNoTracking() on assignment.ConsoleRoleId equals role.Id into roles
            from role in roles.DefaultIfEmpty()
            select new
            {
                user.Id,
                user.Email,
                ConsoleRoleId = (int?)assignment.ConsoleRoleId,
                RoleName = role.Name,
                user.LockoutEnd,
            }).ToListAsync(cancellationToken);

        return rows
            .Select(r => new ConsoleEmployeeItem(
                r.Id, r.Email ?? string.Empty, r.ConsoleRoleId, r.RoleName ?? "—", ResolveStatus(r.LockoutEnd, r.ConsoleRoleId)))
            .OrderBy(i => i.Email)
            .ToList();
    }

    public async Task<ConsoleEmployeeDetails?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null || !await IsEmployeeAsync(userId, cancellationToken))
        {
            return null;
        }

        var assignment = await db.ConsoleRoleAssignments.AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        var roleName = assignment is null
            ? "—"
            : await db.ConsoleRoles.AsNoTracking()
                .Where(r => r.Id == assignment.ConsoleRoleId)
                .Select(r => r.Name)
                .FirstOrDefaultAsync(cancellationToken) ?? "—";

        return new ConsoleEmployeeDetails(
            user.Id, user.Email ?? string.Empty, assignment?.ConsoleRoleId, roleName,
            ResolveStatus(user.LockoutEnd, assignment?.ConsoleRoleId));
    }

    public async Task<ConsoleEmployeeCreateResult> CreateAsync(
        string email, int consoleRoleId, CancellationToken cancellationToken)
    {
        var trimmedEmail = email.Trim();
        if (trimmedEmail.Length == 0)
        {
            return ConsoleEmployeeCreateResult.Failure("Почта не может быть пустой.");
        }

        if (!await db.ConsoleRoles.AsNoTracking().AnyAsync(r => r.Id == consoleRoleId, cancellationToken))
        {
            return ConsoleEmployeeCreateResult.Failure("Роль не найдена.");
        }

        if (await userManager.FindByEmailAsync(trimmedEmail) is not null)
        {
            return ConsoleEmployeeCreateResult.Failure($"Учётная запись с почтой «{trimmedEmail}» уже существует.");
        }

        var temporaryPassword = GenerateTemporaryPassword();
        var user = new ApplicationUser { UserName = trimmedEmail, Email = trimmedEmail, EmailConfirmed = true };
        var createResult = await userManager.CreateAsync(user, temporaryPassword);
        if (!createResult.Succeeded)
        {
            return ConsoleEmployeeCreateResult.Failure(string.Join(" ", createResult.Errors.Select(e => e.Description)));
        }

        await userManager.AddClaimAsync(
            user, new System.Security.Claims.Claim(IConsoleEmployeeAdminService.MustChangePasswordClaimType, "1"));

        db.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = user.Id, ConsoleRoleId = consoleRoleId });
        await db.SaveChangesAsync(cancellationToken);

        return ConsoleEmployeeCreateResult.Success(user.Id, temporaryPassword);
    }

    public async Task<ConsoleEmployeeOperationResult> ChangeRoleAsync(
        string userId, int consoleRoleId, CancellationToken cancellationToken)
    {
        if (!await IsEmployeeAsync(userId, cancellationToken))
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        if (!await db.ConsoleRoles.AsNoTracking().AnyAsync(r => r.Id == consoleRoleId, cancellationToken))
        {
            return ConsoleEmployeeOperationResult.Failure("Роль не найдена.");
        }

        var currentAssignment = await db.ConsoleRoleAssignments.FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (currentAssignment is not null && currentAssignment.ConsoleRoleId != consoleRoleId)
        {
            if (await IsLastActiveTeamManagerAsync(userId, cancellationToken))
            {
                return ConsoleEmployeeOperationResult.Failure(
                    "Это последний сотрудник с правом «Команда и права» — сначала назначьте его кому-то ещё.");
            }
        }

        if (currentAssignment is null)
        {
            db.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = userId, ConsoleRoleId = consoleRoleId });
        }
        else
        {
            currentAssignment.ConsoleRoleId = consoleRoleId;
        }

        await db.SaveChangesAsync(cancellationToken);
        return ConsoleEmployeeOperationResult.Success();
    }

    public async Task<ConsoleEmployeeOperationResult> BlockAsync(
        string userId, string actingUserId, CancellationToken cancellationToken)
    {
        var guardResult = await CheckDangerousActionGuardsAsync(userId, actingUserId, cancellationToken);
        if (guardResult is not null)
        {
            return guardResult;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        await userManager.UpdateSecurityStampAsync(user);
        return ConsoleEmployeeOperationResult.Success();
    }

    public async Task<ConsoleEmployeeOperationResult> UnblockAsync(string userId, CancellationToken cancellationToken)
    {
        if (!await IsEmployeeAsync(userId, cancellationToken))
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        return ConsoleEmployeeOperationResult.Success();
    }

    public async Task<ConsoleEmployeeOperationResult> DeactivateAsync(
        string userId, string actingUserId, CancellationToken cancellationToken)
    {
        var guardResult = await CheckDangerousActionGuardsAsync(userId, actingUserId, cancellationToken);
        if (guardResult is not null)
        {
            return guardResult;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        await userManager.UpdateSecurityStampAsync(user);

        var assignment = await db.ConsoleRoleAssignments.FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (assignment is not null)
        {
            db.ConsoleRoleAssignments.Remove(assignment);
            await db.SaveChangesAsync(cancellationToken);
        }

        return ConsoleEmployeeOperationResult.Success();
    }

    /// <summary>
    /// Общие отказы блокировки и деактивации: нельзя закрыть себе доступ, нельзя оставить
    /// систему без единого сотрудника с правом «Команда и права» (владелец не в счёт — он вне
    /// ролей и не спасает это правило, ровно по требованию карточки).
    /// </summary>
    private async Task<ConsoleEmployeeOperationResult?> CheckDangerousActionGuardsAsync(
        string userId, string actingUserId, CancellationToken cancellationToken)
    {
        if (!await IsEmployeeAsync(userId, cancellationToken))
        {
            return ConsoleEmployeeOperationResult.NotFound();
        }

        if (userId == actingUserId)
        {
            return ConsoleEmployeeOperationResult.Failure("Нельзя заблокировать или деактивировать собственную учётную запись.");
        }

        if (await IsLastActiveTeamManagerAsync(userId, cancellationToken))
        {
            return ConsoleEmployeeOperationResult.Failure(
                "Это последний активный сотрудник с правом «Команда и права» — сначала назначьте его кому-то ещё.");
        }

        return null;
    }

    /// <summary>
    /// Истина, если <paramref name="userId"/> — единственный активный (не заблокированный, не
    /// деактивированный) сотрудник, чья роль несёт <see cref="ConsolePermissions.TeamManage"/>.
    /// </summary>
    private async Task<bool> IsLastActiveTeamManagerAsync(string userId, CancellationToken cancellationToken)
    {
        var teamManagerRoleIds = await db.ConsoleRolePermissions.AsNoTracking()
            .Where(p => p.PermissionKey == ConsolePermissions.TeamManage)
            .Select(p => p.ConsoleRoleId)
            .ToListAsync(cancellationToken);
        if (teamManagerRoleIds.Count == 0)
        {
            return false;
        }

        var otherActiveManagers = await (
            from assignment in db.ConsoleRoleAssignments.AsNoTracking()
            join user in db.Users.AsNoTracking() on assignment.UserId equals user.Id
            where assignment.UserId != userId
                && teamManagerRoleIds.Contains(assignment.ConsoleRoleId)
                && (user.LockoutEnd == null || user.LockoutEnd < DateTimeOffset.UtcNow)
            select assignment.UserId).AnyAsync(cancellationToken);

        var thisUserIsManager = await db.ConsoleRoleAssignments.AsNoTracking()
            .AnyAsync(a => a.UserId == userId && teamManagerRoleIds.Contains(a.ConsoleRoleId), cancellationToken);

        return thisUserIsManager && !otherActiveManagers;
    }

    /// <summary>
    /// Учётные записи, которые сотрудниками не являются никогда — продавец и владелец несут
    /// роль Identity (<c>Seller</c>/<c>Owner</c>), сотрудник — ни одной, даже деактивированный
    /// (роль консоли снята, но роли Identity у него и не было). Это структурный признак «не
    /// сотрудник», не наоборот: без роли Identity и с назначением или без — сотрудник.
    /// </summary>
    private Task<HashSet<string>> NonEmployeeUserIdsAsync(CancellationToken cancellationToken) =>
        db.UserRoles.AsNoTracking().Select(r => r.UserId).ToHashSetAsync(cancellationToken);

    private async Task<bool> IsEmployeeAsync(string userId, CancellationToken cancellationToken)
    {
        var hasIdentityRole = await db.UserRoles.AsNoTracking().AnyAsync(r => r.UserId == userId, cancellationToken);
        if (hasIdentityRole)
        {
            return false;
        }

        return await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken);
    }

    private static ConsoleEmployeeStatus ResolveStatus(DateTimeOffset? lockoutEnd, int? consoleRoleId)
    {
        var isLockedOut = lockoutEnd is { } end && end > DateTimeOffset.UtcNow;
        if (!isLockedOut)
        {
            return ConsoleEmployeeStatus.Active;
        }

        return consoleRoleId is null ? ConsoleEmployeeStatus.Deactivated : ConsoleEmployeeStatus.Blocked;
    }

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string special = "!@#$%";
        const string all = upper + lower + digits;

        var required = new[] { Pick(upper), Pick(lower), Pick(digits), Pick(special) };
        var rest = Enumerable.Range(0, 8).Select(_ => Pick(all)).ToArray();
        var combined = required.Concat(rest).ToList();

        // Категории всегда попадают на фиксированные первые позиции без перемешивания — этого
        // достаточно для политики пароля Identity (по одному символу каждой категории где-то
        // в строке) и проще, чем оправдывать перетасовку для одноразового пароля, который тут
        // же меняется при первом входе.
        return new string([.. combined]);

        static char Pick(string alphabet) => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
    }
}
