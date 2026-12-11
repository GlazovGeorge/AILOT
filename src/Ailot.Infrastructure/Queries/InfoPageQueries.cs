using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Queries;

/// <inheritdoc cref="IInfoPageQueries"/>
internal sealed class InfoPageQueries(AilotDbContext db) : IInfoPageQueries
{
    public async Task<InfoPage?> GetActiveAsync(string slug, CancellationToken cancellationToken)
    {
        Slug parsedSlug;
        try
        {
            parsedSlug = Slug.Create(slug);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return await db.InfoPages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Slug == parsedSlug && p.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<InfoPageNavItem>> GetActiveNavItemsAsync(CancellationToken cancellationToken) =>
        await db.InfoPages.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Title)
            .Select(p => new InfoPageNavItem(p.Slug.Value, p.Title))
            .ToListAsync(cancellationToken);
}
