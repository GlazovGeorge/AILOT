using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Replaces a product's solution–problem links by the executor's drafts. Unknown dictionary keys are
/// rejected before anything is removed, so a bad draft never leaves the product without its links.
/// </summary>
internal sealed class ProductProblemsService(AilotDbContext db) : IProductProblemsService
{
    public async Task SetProblemsAsync(
        int productId, IReadOnlyList<SolutionProblemDraft> drafts, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(item => item.SolvedProblems)
            .FirstOrDefaultAsync(item => item.Id == productId, cancellationToken)
            ?? throw new InvalidOperationException("Решение не найдено.");

        // A published card promises a result: every link must carry at least one measurable metric.
        // The check is here, at the write point, so no screen can publish a card without metrics.
        if (product.IsActive && drafts.Any(draft => draft.Metrics.Count == 0))
        {
            throw new InvalidOperationException(
                "Решение активно: у каждой проблемы заполните хотя бы один показатель с целью.");
        }

        var keys = drafts
            .Select(draft => draft.ProblemKey)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var problems = await db.ProblemTypes
            .Where(problem => problem.IsActive && keys.Contains(problem.Key))
            .ToListAsync(cancellationToken);

        var unknown = keys
            .Where(key => !problems.Any(problem => problem.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
            .Order()
            .ToList();
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException("Неизвестные проблемы словаря: " + string.Join(", ", unknown) + ".");
        }

        var problemsByKey = problems.ToDictionary(problem => problem.Key, StringComparer.OrdinalIgnoreCase);
        db.SolutionProblems.RemoveRange(product.SolvedProblems);

        foreach (var draft in drafts)
        {
            var problem = problemsByKey[draft.ProblemKey];
            db.SolutionProblems.Add(new SolutionProblem(product, problem, draft.Description, draft.Metrics));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
