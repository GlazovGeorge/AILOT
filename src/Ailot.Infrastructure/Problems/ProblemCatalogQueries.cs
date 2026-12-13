using Ailot.Application;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Problems;

/// <summary>Read side of the problem catalog.</summary>
internal sealed class ProblemCatalogQueries(AilotDbContext db) : IProblemCatalogQueries
{
    public async Task<IReadOnlyList<ProblemAreaItem>> GetAreasAsync(CancellationToken cancellationToken)
    {
        return await db.ProblemAreas
            .AsNoTracking()
            .OrderBy(area => area.DisplayOrder)
            .ThenBy(area => area.Id)
            .Select(area => new ProblemAreaItem(area.Id, area.Name, area.DisplayOrder))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProblemTypeItem>> GetProblemsAsync(
        bool onlyActive, CancellationToken cancellationToken)
    {
        var query = db.ProblemTypes.AsNoTracking();
        if (onlyActive)
        {
            query = query.Where(problem => problem.IsActive);
        }

        return await query
            .OrderBy(problem => problem.Area.DisplayOrder)
            .ThenBy(problem => problem.Id)
            .Select(problem => new ProblemTypeItem(
                problem.Id,
                problem.Key,
                problem.Name,
                problem.Description,
                problem.DefaultIndicators,
                problem.ProblemAreaId,
                problem.Area.Name,
                problem.IsActive))
            .ToListAsync(cancellationToken);
    }
}
