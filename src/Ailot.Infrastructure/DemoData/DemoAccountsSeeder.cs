using System.Globalization;
using System.Security.Claims;
using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.ConsoleAdmin;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.DemoData;

/// <summary>
/// Seeds the demo accounts: developers attached to demo sellers, buyers linked to customer records
/// with corporate entities, and the console team with permission-limited roles. Idempotent by
/// natural keys (email, seller slug, console role name) — a re-run creates nothing twice. Gated by
/// <c>Demo:SeedAccounts</c>; the shared demo password comes from <c>Demo:Password</c> and is never
/// a repository constant.
/// </summary>
public static class DemoAccountsSeeder
{
    /// <summary>Runs the account seed; gated by <c>Demo:SeedAccounts</c> and <c>Demo:Password</c>.</summary>
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var options = services.GetService<IOptions<DemoOptions>>()?.Value ?? new DemoOptions();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoAccountsSeeder));

        if (!options.SeedAccounts)
        {
            logger.LogInformation("Демо-учётные записи не заводятся: Demo:SeedAccounts выключен.");
            return;
        }

        if (string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning(
                "Демо-учётные записи не заводятся: не задан Demo:Password (задайте его в user-secrets или переменной окружения).");
            return;
        }

        var db = services.GetRequiredService<AilotDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await EnsureIdentityRolesAsync(roleManager);

        var created = 0;
        var repaired = 0;

        created += await SeedDevelopersAsync(db, userManager, options.Password, logger, cancellationToken);
        (created, repaired) = await SeedBuyersAsync(db, userManager, options.Password, logger, cancellationToken);
        created += await SeedCustomerCompaniesAsync(db, logger, cancellationToken);
        created += await SeedConsoleTeamAsync(db, userManager, options.Password, logger, cancellationToken);

        logger.LogInformation("Демо-учётные записи: создано {Created}, восстановлено связей {Repaired}.", created, repaired);
    }

    private static async Task EnsureIdentityRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { IdentityRoles.Seller, IdentityRoles.Buyer, IdentityRoles.Owner })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task<int> SeedDevelopersAsync(
        AilotDbContext db,
        UserManager<ApplicationUser> userManager,
        string password,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var created = 0;

        foreach (var seed in DemoSeedData.Developers)
        {
            var user = await userManager.FindByEmailAsync(seed.Email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = seed.Email, Email = seed.Email, EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    logger.LogWarning(
                        "Демо-разработчик {Email} не создан: {Errors}",
                        seed.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
                    continue;
                }

                created++;
            }

            if (!await userManager.IsInRoleAsync(user, IdentityRoles.Seller))
            {
                await userManager.AddToRoleAsync(user, IdentityRoles.Seller);
            }

            var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Slug == Slug.Create(seed.SellerSlug), cancellationToken);
            if (seller is null)
            {
                seller = new Seller(
                    Slug.Create(seed.SellerSlug), seed.SellerName, seed.SellerDescription,
                    "Оплата по подтверждённому результату, эскроу.", "Внедрение на объекте заказчика.");
                seller.SetProfile(seed.Industries, seed.Stack);
                seller.AttachAccount(user.Id);
                // Заявка в консоли выглядит поданной в прошлом, а не в момент запуска.
                db.Entry(seller).Property(s => s.CreatedAtUtc).CurrentValue = DateTime.UtcNow.AddDays(seed.AgeDays);
                db.Sellers.Add(seller);
                await db.SaveChangesAsync(cancellationToken);
                continue;
            }

            if (seller.UserId is null)
            {
                seller.AttachAccount(user.Id);
                await db.SaveChangesAsync(cancellationToken);
            }
            else if (seller.UserId != user.Id)
            {
                logger.LogWarning(
                    "Демо-разработчик {Email} не привязан: у продавца {Slug} уже есть другая учётная запись.",
                    seed.Email, seed.SellerSlug);
            }
        }

        return created;
    }

    private static async Task<(int Created, int Repaired)> SeedBuyersAsync(
        AilotDbContext db,
        UserManager<ApplicationUser> userManager,
        string password,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var created = 0;
        var repaired = 0;
        var now = DateTime.UtcNow;

        foreach (var seed in DemoSeedData.Buyers)
        {
            var user = await userManager.FindByEmailAsync(seed.Email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = seed.Email, Email = seed.Email, EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    logger.LogWarning(
                        "Демо-покупатель {Email} не создан: {Errors}",
                        seed.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
                    continue;
                }

                created++;
            }

            if (!await userManager.IsInRoleAsync(user, IdentityRoles.Buyer))
            {
                await userManager.AddToRoleAsync(user, IdentityRoles.Buyer);
            }

            var claims = await userManager.GetClaimsAsync(user);
            if (!claims.Any(c => c.Type == BuyerClaimTypes.Name))
            {
                await userManager.AddClaimAsync(user, new Claim(BuyerClaimTypes.Name, seed.Name));
            }

            // Оформление под учётной записью требует согласия; у демо-клиента оно уже дано.
            var customer = await DemoSeedData.EnsureBuyerCustomerAsync(db, seed, now, cancellationToken);
            if (customer.UserId is null)
            {
                customer.LinkUser(user.Id);
                await db.SaveChangesAsync(cancellationToken);
                repaired++;
            }
            else if (customer.UserId != user.Id)
            {
                logger.LogWarning(
                    "Демо-покупатель {Email} не привязан: клиентская запись #{CustomerId} уже принадлежит другой учётной записи.",
                    seed.Email, customer.Id);
            }
        }

        return (created, repaired);
    }

    private static async Task<int> SeedCustomerCompaniesAsync(
        AilotDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        var created = 0;

        foreach (var seed in DemoSeedData.Buyers.Where(b => b.CompanyName is not null && b.CompanyInn is not null))
        {
            var normalizedEmail = ContactNormalizer.NormalizeEmail(seed.Email);
            var customerId = await db.Customers.AsNoTracking()
                .Where(c => c.NormalizedEmail == normalizedEmail)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (customerId is null)
            {
                logger.LogWarning("Юрлицо {Company} не заведено: клиент {Email} не найден.", seed.CompanyName, seed.Email);
                continue;
            }

            var exists = await db.CustomerCompanies.AnyAsync(
                c => c.CustomerId == customerId.Value && c.Inn == seed.CompanyInn, cancellationToken);
            if (exists)
            {
                continue;
            }

            db.CustomerCompanies.Add(new CustomerCompany(customerId.Value, seed.CompanyName!, seed.CompanyInn!));
            await db.SaveChangesAsync(cancellationToken);
            created++;
        }

        return created;
    }

    private static async Task<int> SeedConsoleTeamAsync(
        AilotDbContext db,
        UserManager<ApplicationUser> userManager,
        string password,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var created = 0;

        foreach (var roleSeed in ConsoleRoles)
        {
            var role = await db.ConsoleRoles.FirstOrDefaultAsync(r => r.Name == roleSeed.Name, cancellationToken);
            if (role is null)
            {
                role = new ConsoleRole { Name = roleSeed.Name, IsProtected = false };
                db.ConsoleRoles.Add(role);
                await db.SaveChangesAsync(cancellationToken);
            }

            var existingKeys = await db.ConsoleRolePermissions
                .Where(p => p.ConsoleRoleId == role.Id)
                .Select(p => p.PermissionKey)
                .ToListAsync(cancellationToken);
            var missingKeys = roleSeed.PermissionKeys.Except(existingKeys).ToList();
            if (missingKeys.Count > 0)
            {
                foreach (var key in missingKeys)
                {
                    db.ConsoleRolePermissions.Add(new ConsoleRolePermission
                    {
                        ConsoleRoleId = role.Id,
                        PermissionKey = key,
                    });
                }

                await db.SaveChangesAsync(cancellationToken);
            }
        }

        foreach (var employeeSeed in Employees)
        {
            var role = await db.ConsoleRoles.FirstOrDefaultAsync(r => r.Name == employeeSeed.RoleName, cancellationToken);
            if (role is null)
            {
                logger.LogWarning("Сотрудник {Email} не создан: роль «{Role}» не найдена.", employeeSeed.Email, employeeSeed.RoleName);
                continue;
            }

            var user = await userManager.FindByEmailAsync(employeeSeed.Email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = employeeSeed.Email, Email = employeeSeed.Email, EmailConfirmed = true };
                var result = await userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    logger.LogWarning(
                        "Демо-сотрудник {Email} не создан: {Errors}",
                        employeeSeed.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
                    continue;
                }

                created++;
            }

            // Сотрудник консоли не несёт роли Identity намеренно: именно по её отсутствию команда
            // консоли отличает сотрудника от продавца/покупателя/владельца.
            var assignment = await db.ConsoleRoleAssignments.FirstOrDefaultAsync(a => a.UserId == user.Id, cancellationToken);
            if (assignment is null)
            {
                db.ConsoleRoleAssignments.Add(new ConsoleRoleAssignment { UserId = user.Id, ConsoleRoleId = role.Id });
                await db.SaveChangesAsync(cancellationToken);
            }
            else if (assignment.ConsoleRoleId != role.Id)
            {
                logger.LogWarning(
                    "Демо-сотрудник {Email} не переведён в роль «{Role}»: у него уже другая роль консоли.",
                    employeeSeed.Email, employeeSeed.RoleName);
            }
        }

        return created;
    }

    private sealed record ConsoleRoleSeed(string Name, IReadOnlyList<string> PermissionKeys);

    private sealed record EmployeeSeed(string Email, string RoleName);

    private static readonly ConsoleRoleSeed[] ConsoleRoles =
    [
        new("Менеджер заявок",
        [
            ConsolePermissions.OrdersView, ConsolePermissions.OrdersEdit, ConsolePermissions.OrdersExport,
            ConsolePermissions.CustomersView, ConsolePermissions.CustomersEdit,
        ]),
        new("Модератор",
        [
            ConsolePermissions.ReviewsModerate, ConsolePermissions.QuestionsDelete,
            ConsolePermissions.ProductsView, ConsolePermissions.ProductsHide,
        ]),
        new("Контент-менеджер",
        [
            ConsolePermissions.PagesEdit, ConsolePermissions.PromoEdit,
            ConsolePermissions.DesignView, ConsolePermissions.DesignEdit,
            ConsolePermissions.DictionariesEdit,
        ]),
        new("Аналитик",
        [
            ConsolePermissions.ReportsView, ConsolePermissions.CustomersView, ConsolePermissions.AuditView,
        ]),
    ];

    private static readonly EmployeeSeed[] Employees =
    [
        new("manager@ailot.demo", "Менеджер заявок"),
        new("moderator@ailot.demo", "Модератор"),
        new("content@ailot.demo", "Контент-менеджер"),
        new("analyst@ailot.demo", "Аналитик"),
    ];
}
