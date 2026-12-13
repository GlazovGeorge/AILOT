using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Problems;

/// <summary>
/// Replaces a product's requirement and recommendation rows by the executor's drafts and resets the
/// cached product page, so the customer sees the new rows immediately. Empty texts are rejected
/// before anything is changed.
/// </summary>
internal sealed class ProductRequirementsService(
    AilotDbContext db,
    ICatalogCacheInvalidator cacheInvalidator) : IProductRequirementsService
{
    public async Task SetRequirementsAsync(
        int productId, IReadOnlyList<SolutionRequirementDraft> drafts, CancellationToken cancellationToken)
    {
        foreach (var draft in drafts)
        {
            if (string.IsNullOrWhiteSpace(draft.Text))
            {
                throw new ArgumentException("Текст требования не может быть пустым.");
            }
        }

        var product = await db.Products
            .Include(item => item.Seller)
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == productId, cancellationToken)
            ?? throw new InvalidOperationException("Решение не найдено.");

        var existing = await db.SolutionRequirements
            .Where(row => row.ProductId == productId)
            .ToListAsync(cancellationToken);
        db.SolutionRequirements.RemoveRange(existing);

        var order = 0;
        foreach (var draft in drafts)
        {
            db.SolutionRequirements.Add(new SolutionRequirement(product, draft.Kind, draft.Text, order++));
        }

        await db.SaveChangesAsync(cancellationToken);

        // The product page is output-cached; the swap must not leave the old rows visible.
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value,
            [product.Category.Slug.Value],
            product.Seller.Slug.Value,
            cancellationToken);
    }
}
