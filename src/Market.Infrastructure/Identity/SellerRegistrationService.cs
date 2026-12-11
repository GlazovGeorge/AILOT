using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Market.Infrastructure.Identity;

/// <inheritdoc cref="ISellerRegistrationService"/>
internal sealed class SellerRegistrationService(
    MarketDbContext db, UserManager<ApplicationUser> userManager, ILogger<SellerRegistrationService> logger)
    : ISellerRegistrationService
{
    public async Task<SellerRegistrationResult> RegisterAsync(
        string sellerName, string email, string password, string description, int? referralProgramId,
        CancellationToken cancellationToken)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            // Адрес уже занят — не ошибка для вызывающей стороны (анти-энумерация): тот же ответ,
            // что при успехе, ничего не создаём и не отправляем повторно.
            // Фиктивный хеш пароля той же стоимости, что и настоящая регистрация: без него
            // этот путь на порядок быстрее пути «адрес свободен» — сам факт занятости адреса
            // становится измеримым по времени ответа, не только по тексту.
            userManager.PasswordHasher.HashPassword(existingUser, password);
            return new SellerRegistrationResult(AccountCreated: false, UserId: null, EmailConfirmationToken: null, []);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser { UserName = email, Email = email };
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            var errors = created.Errors.Select(e => e.Description).ToList();
            return new SellerRegistrationResult(AccountCreated: false, UserId: null, EmailConfirmationToken: null, errors);
        }

        await userManager.AddToRoleAsync(user, IdentityRoles.Seller);

        var slug = await SellerSlugGenerator.GenerateUniqueAsync(db, sellerName, cancellationToken);
        var seller = Seller.Register(slug, sellerName, description, user.Id);
        if (referralProgramId is { } programId)
        {
            seller.AttributeReferral(programId);
        }
        db.Sellers.Add(seller);
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);

        logger.LogInformation("Заявка продавца принята: {SellerId}, {Slug}", seller.Id, seller.Slug.Value);

        return new SellerRegistrationResult(AccountCreated: true, user.Id, token, []);
    }
}
