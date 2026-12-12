using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ailot.Infrastructure.Catalog;

/// <summary>
/// Seeds the blind matching candidates from the demo executors: the names stay hidden until the customer
/// shortlists the candidate. Idempotent: any candidate stops it.
/// </summary>
public static class BlindMatchingSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<AilotDbContext>();
        if (await db.BlindCandidates.AnyAsync(cancellationToken))
        {
            return;
        }

        var sellers = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Take(4)
            .ToListAsync(cancellationToken);
        if (sellers.Count == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var candidates = new List<BlindCandidate>();
        for (var index = 0; index < sellers.Count; index++)
        {
            var seller = sellers[index];
            candidates.Add(new BlindCandidate(
                index + 1,
                seller.Name,
                index == 1 ? "ML-модели, API, 1С" : index == 2 ? "LLM, витрина, интеграции" : "LLM, RAG, API",
                string.IsNullOrWhiteSpace(seller.Industries) ? "Универсальные задачи" : seller.Industries,
                2 + index % 3,
                now));
        }

        db.BlindCandidates.AddRange(candidates);
        await db.SaveChangesAsync(cancellationToken);
    }
}
