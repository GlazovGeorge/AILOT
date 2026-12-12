using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Assistant of the decision maker: answers the question about the platform with a short answer and the
/// links to the sources. The answer is composed from the demo data; the prototype has no external AI.
/// </summary>
public sealed class AssistantModel(AilotDbContext db) : PageModel
{
    /// <summary>Question of the decision maker.</summary>
    [BindProperty]
    public string Question { get; set; } = "Кто может сделать ИИ-контроль качества на производстве?";

    /// <summary>Answer of the last question.</summary>
    public LprAssistant.Answer? Answer { get; private set; }

    /// <summary>Example questions of the screen.</summary>
    public IReadOnlyList<string> Examples { get; } =
    [
        "Кто может сделать ИИ-контроль качества на производстве?",
        "Какие подтверждённые кейсы есть на площадке?",
        "Сколько стоят решения в каталоге?",
        "Что с требованиями 152-ФЗ и compliance?",
    ];

    /// <summary>Answers the question by the demo data.</summary>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var snapshot = await BuildSnapshotAsync(cancellationToken);
        Answer = LprAssistant.AnswerQuestion(Question, snapshot);
        return Page();
    }

    /// <summary>Answers a sample question from the screen.</summary>
    public async Task<IActionResult> OnPostExampleAsync(string question, CancellationToken cancellationToken)
    {
        Question = question;
        var snapshot = await BuildSnapshotAsync(cancellationToken);
        Answer = LprAssistant.AnswerQuestion(Question, snapshot);
        return Page();
    }

    private async Task<LprAssistant.Snapshot> BuildSnapshotAsync(CancellationToken cancellationToken)
    {
        var sellers = await db.Sellers
            .Where(seller => seller.State == SellerState.Active)
            .OrderBy(seller => seller.Name)
            .Select(seller => new
            {
                seller.Id,
                seller.Name,
                seller.Industries,
                seller.Stack,
                seller.UserId,
                seller.VerifiedAtUtc,
                seller.Slug,
            })
            .ToListAsync(cancellationToken);
        var proSellers = (await db.ProSubscriptions
            .Where(subscription => subscription.Plan == ProPlan.Pro)
            .Select(subscription => subscription.SellerName)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var productCounts = await db.Products
            .Where(product => product.IsActive)
            .GroupBy(product => product.SellerId)
            .Select(group => new { SellerId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var caseCounts = await db.ConfirmedCases
            .GroupBy(item => item.ExecutorUserId)
            .Select(group => new { UserId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var sellerByUserId = sellers
            .Where(seller => seller.UserId is not null)
            .ToDictionary(seller => seller.UserId!, seller => seller.Name);

        var cases = await db.ConfirmedCases
            .OrderByDescending(item => item.CreatedAtUtc)
            .Take(10)
            .ToListAsync(cancellationToken);
        var products = await db.Products
            .Where(product => product.IsActive)
            .OrderBy(product => product.PriceKopecks)
            .Take(12)
            .Select(product => new
            {
                product.Name,
                product.PriceKopecks,
                product.Industry,
                product.Slug,
                SellerName = product.Seller.Name,
            })
            .ToListAsync(cancellationToken);
        var prices = await db.Products
            .Where(product => product.IsActive)
            .Select(product => product.PriceKopecks)
            .ToListAsync(cancellationToken);
        prices.Sort();
        var medianPrice = prices.Count == 0 ? 0 : prices[prices.Count / 2];

        return new LprAssistant.Snapshot(
            sellers.Select(seller => new LprAssistant.SellerFact(
                seller.Name,
                string.IsNullOrWhiteSpace(seller.Industries) ? "не указаны" : seller.Industries!,
                string.IsNullOrWhiteSpace(seller.Stack) ? "не указан" : seller.Stack!,
                caseCounts.FirstOrDefault(item => item.UserId == seller.UserId)?.Count ?? 0,
                productCounts.FirstOrDefault(item => item.SellerId == seller.Id)?.Count ?? 0,
                seller.VerifiedAtUtc is not null,
                proSellers.Contains(seller.Name),
                $"/seller/{seller.Slug}")).ToList(),
            cases.Select(item => new LprAssistant.CaseFact(
                item.Title,
                item.Result,
                item.Term,
                sellerByUserId.GetValueOrDefault(item.ExecutorUserId, "исполнитель площадки"),
                "/Test/Cases")).ToList(),
            products.Select(product => new LprAssistant.ProductFact(
                product.Name,
                product.SellerName,
                product.PriceKopecks,
                product.Industry,
                $"/product/{product.Slug}")).ToList(),
            medianPrice);
    }
}
