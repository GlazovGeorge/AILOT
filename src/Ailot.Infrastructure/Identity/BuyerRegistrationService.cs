using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace Ailot.Infrastructure.Identity;

/// <inheritdoc cref="IBuyerRegistrationService"/>
internal sealed class BuyerRegistrationService(AilotDbContext db, UserManager<ApplicationUser> userManager)
    : IBuyerRegistrationService
{
    public async Task<BuyerRegistrationResult> RegisterAsync(
        string name, string email, string password, int? referralProgramId, CancellationToken cancellationToken)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            // Адрес уже занят — не ошибка для вызывающей стороны (анти-энумерация), тот же приём,
            // что у регистрации продавца: фиктивный хеш пароля той же стоимости, чтобы время ответа
            // не выдавало занятость адреса.
            userManager.PasswordHasher.HashPassword(existingUser, password);
            return new BuyerRegistrationResult(AccountCreated: false, UserId: null, EmailConfirmationToken: null, []);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser { UserName = email, Email = email };
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            var errors = created.Errors.Select(e => e.Description).ToList();
            return new BuyerRegistrationResult(AccountCreated: false, UserId: null, EmailConfirmationToken: null, errors);
        }

        await userManager.AddToRoleAsync(user, IdentityRoles.Buyer);
        await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(BuyerClaimTypes.Name, name));
        if (RegistrationBonus.IsAvailableAt(DateTimeOffset.UtcNow))
        {
            var bonus = await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(RegistrationBonus.ClaimType, "true"));
            if (!bonus.Succeeded)
            {
                return new BuyerRegistrationResult(AccountCreated: false, UserId: null, EmailConfirmationToken: null,
                    bonus.Errors.Select(error => error.Description).ToList());
            }
        }
        if (referralProgramId is { } programId)
        {
            await userManager.AddClaimAsync(
                user, new System.Security.Claims.Claim(BuyerClaimTypes.ReferralProgram, programId.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        await transaction.CommitAsync(cancellationToken);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);

        return new BuyerRegistrationResult(AccountCreated: true, user.Id, token, []);
    }
}
