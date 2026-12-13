using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Problems;

/// <summary>Read side of the solution requirements and recommendations.</summary>
internal sealed class ProductRequirementQueries(AilotDbContext db) : IProductRequirementQueries
{
    public async Task<IReadOnlyList<SolutionRequirementItem>> GetForProductAsync(
        int productId, CancellationToken cancellationToken)
    {
        return await db.SolutionRequirements
            .AsNoTracking()
            .Where(row => row.ProductId == productId)
            .OrderBy(row => row.DisplayOrder)
            .ThenBy(row => row.Id)
            .Select(row => new SolutionRequirementItem(row.Id, row.Kind, row.Text))
            .ToListAsync(cancellationToken);
    }
}
