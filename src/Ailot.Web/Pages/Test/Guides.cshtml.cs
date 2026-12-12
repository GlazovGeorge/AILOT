using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Library of guides and templates: the practical articles of the platform with the category rubrication
/// and the search over the titles, the summaries and the tags.
/// </summary>
public sealed class GuidesModel(AilotDbContext db) : PageModel
{
    /// <summary>Search query.</summary>
    public string? Query { get; private set; }

    /// <summary>Active category filter.</summary>
    public string? Category { get; private set; }

    /// <summary>Categories of the library.</summary>
    public IReadOnlyList<string> Categories { get; private set; } = [];

    /// <summary>Guides after the filters.</summary>
    public IReadOnlyList<GuideItem> Guides { get; private set; } = [];

    /// <summary>Opened guide, when a guide is selected.</summary>
    public GuideItem? Opened { get; private set; }

    public async Task OnGetAsync(string? q, string? category, Guid? guideId, CancellationToken cancellationToken)
    {
        Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        Categories = await db.Guides
            .Select(guide => guide.Category)
            .Distinct()
            .OrderBy(value => value)
            .ToListAsync(cancellationToken);

        var query = db.Guides.AsQueryable();
        if (Category is not null)
        {
            query = query.Where(guide => guide.Category == Category);
        }

        if (Query is not null)
        {
            var term = Query.ToLowerInvariant();
            query = query.Where(guide =>
                guide.Title.ToLower().Contains(term)
                || guide.Summary.ToLower().Contains(term)
                || guide.Tags.ToLower().Contains(term)
                || guide.Body.ToLower().Contains(term));
        }

        Guides = await query
            .OrderBy(guide => guide.Category)
            .ThenBy(guide => guide.Title)
            .ToListAsync(cancellationToken);

        if (guideId is { } id)
        {
            Opened = await db.Guides.FirstOrDefaultAsync(guide => guide.Id == id, cancellationToken);
        }
    }
}
