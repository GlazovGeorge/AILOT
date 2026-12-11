using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Customers;

/// <inheritdoc cref="IBuyerAccountService"/>
internal sealed class BuyerAccountService(MarketDbContext db, IReviewService reviews) : IBuyerAccountService
{
    public async Task LinkOrCreateCustomerAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException($"Учётная запись {userId} не найдена.");

        var normalizedEmail = ContactNormalizer.NormalizeEmail(user.Email);
        var customer = await db.Customers
            .FirstOrDefaultAsync(c => c.NormalizedEmail == normalizedEmail, cancellationToken);

        if (customer is null)
        {
            var name = await db.UserClaims
                .Where(c => c.UserId == userId && c.ClaimType == BuyerClaimTypes.Name)
                .Select(c => c.ClaimValue)
                .FirstOrDefaultAsync(cancellationToken) ?? user.Email!;

            customer = new Customer(name, user.Email, null, string.Empty);
            customer.SetConsent(DateTime.UtcNow, "регистрация покупателя");
            db.Customers.Add(customer);
        }

        customer.LinkUser(userId);

        // Регистрация засчитывается программе, по ссылке которой пришёл покупатель, — один раз:
        // клиент, уже засчитанный программе, при повторной регистрации её не меняет.
        var referralClaim = await db.UserClaims
            .Where(c => c.UserId == userId && c.ClaimType == BuyerClaimTypes.ReferralProgram)
            .Select(c => c.ClaimValue)
            .FirstOrDefaultAsync(cancellationToken);
        if (int.TryParse(referralClaim, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var programId)
            && await db.ReferralPrograms.AnyAsync(p => p.Id == programId, cancellationToken))
        {
            customer.AttributeReferral(programId);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<BuyerProfile?> GetProfileAsync(string userId, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        return customer is null
            ? null
            : new BuyerProfile(
                customer.Name, customer.Email, customer.Phone, customer.Id, customer.ConsentAtUtc,
                customer.Status == CustomerStatus.Blocked);
    }

    public async Task<BuyerAccountResult> UpdateProfileAsync(
        string userId, string name, string? phone, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (customer is null)
        {
            return BuyerAccountResult.Failure("Клиентская запись не найдена.");
        }

        customer.UpdateProfile(name, customer.Email, phone, customer.Comment);
        await db.SaveChangesAsync(cancellationToken);

        return BuyerAccountResult.Success();
    }

    public async Task DeleteCustomerAsync(string userId, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (customer is null)
        {
            return;
        }

        // Заказы не удаляются — контакты в них свой снимок (Order.Contact), не ссылка на клиента;
        // Orders.CustomerId станет NULL правилом FK (ON DELETE SET NULL) — тот же приём, что
        // удаление клиента в консоли. Отзывы — псевдонимизация явным вызовом, тем же приёмом.
        await reviews.AnonymizeForCustomerAsync(customer.Id, cancellationToken);
        db.Customers.Remove(customer);
        await db.SaveChangesAsync(cancellationToken);
    }
}
