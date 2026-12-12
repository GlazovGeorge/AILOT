using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the demo executor verifications: the verified sellers get confirmed requisites and the owner
/// identity, the remaining seller waits for the operator. Idempotent: any verification stops it.
/// </summary>
public static class ExecutorVerificationSeeder
{
    private static readonly string[] OwnerNames =
    [
        "Георгий Глазов",
        "Анна Смирнова",
        "Павел Орлов",
        "Мария Ковалёва",
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.ExecutorVerifications.AnyAsync(cancellationToken))
        {
            return;
        }

        var sellers = await db.Sellers.OrderBy(seller => seller.Name).ToListAsync(cancellationToken);
        if (sellers.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var verifications = new List<ExecutorVerification>();
        for (var index = 0; index < sellers.Count; index++)
        {
            var seller = sellers[index];
            var legalForm = index % 2 == 0 ? ExecutorLegalForm.Company : ExecutorLegalForm.IndividualEntrepreneur;
            var inn = legalForm == ExecutorLegalForm.Company ? "77012345" + (10 + index).ToString() : "7701234567" + index.ToString("00");
            var ogrn = legalForm == ExecutorLegalForm.Company
                ? "102770013" + (1000 + index).ToString()
                : "3045001160001" + (50 + index).ToString();
            var verification = new ExecutorVerification(
                seller.Id,
                legalForm,
                inn,
                ogrn,
                OwnerNames[index % OwnerNames.Length],
                now.AddDays(-14));
            if (seller.VerifiedAtUtc is { } verifiedAt)
            {
                verification.Approve(verifiedAt);
            }

            verifications.Add(verification);
        }

        db.ExecutorVerifications.AddRange(verifications);
        await db.SaveChangesAsync(cancellationToken);
    }
}
