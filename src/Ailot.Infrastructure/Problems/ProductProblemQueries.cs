using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Problems;

/// <summary>Read side of the solution–problem links.</summary>
internal sealed class ProductProblemQueries(AilotDbContext db) : IProductProblemQueries
{
    public async Task<IReadOnlyList<SolutionProblemItem>> GetForProductAsync(
        int productId, CancellationToken cancellationToken)
    {
        return await db.SolutionProblems
            .AsNoTracking()
            .Where(link => link.ProductId == productId)
            .OrderBy(link => link.Problem.Area.DisplayOrder)
            .ThenBy(link => link.Id)
            .Select(link => new SolutionProblemItem(
                link.Id,
                link.Problem.Key,
                link.Problem.Name,
                link.Problem.Area.Name,
                link.Description,
                link.Metrics))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductProblemMatch>> FindProductsForProblemsAsync(
        IReadOnlyCollection<string> problemKeys, CancellationToken cancellationToken)
    {
        if (problemKeys.Count == 0)
        {
            return [];
        }

        var normalized = problemKeys
            .Select(key => key.ToLowerInvariant())
            .ToHashSet(StringComparer.Ordinal);

        var links = await db.SolutionProblems
            .AsNoTracking()
            .Where(link => link.Product.IsActive && normalized.Contains(link.Problem.Key.ToLower()))
            .Select(link => new
            {
                link.ProductId,
                link.Product.Name,
                Slug = link.Product.Slug.Value,
                SellerName = link.Product.Seller.Name,
                Key = link.Problem.Key,
                link.Metrics,
            })
            .ToListAsync(cancellationToken);

        return links
            .GroupBy(link => link.ProductId)
            .Select(group => new ProductProblemMatch(
                group.Key,
                group.First().Name,
                group.First().Slug,
                group.First().SellerName,
                group.Select(link => link.Key).Distinct(StringComparer.Ordinal).Order().ToList(),
                group.Sum(link => link.Metrics.Count)))
            .OrderByDescending(match => match.MatchedKeys.Count)
            .ThenBy(match => match.ProductId)
            .ToList();
    }
}
