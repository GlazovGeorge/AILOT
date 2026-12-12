using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Moderation queue of the platform: solution cards, reviews and questions wait for the moderator. The
/// platform text check gives a hint and a proposed verdict, the moderator closes the item. The large
/// language model is not connected: the hint is a transparent heuristic marked as a demo one.
/// </summary>
public sealed class ModerationModel(AilotDbContext db) : PageModel
{
    /// <summary>Items of the queue, pending ones first.</summary>
    public IReadOnlyList<ModerationItem> Items { get; private set; } = [];

    /// <summary>Number of items waiting for the decision.</summary>
    public int PendingCount { get; private set; }

    /// <summary>Number of items the last model run checked.</summary>
    public int CheckedByLastRun { get; private set; }

    public async Task OnGetAsync(int? checkedItems, CancellationToken cancellationToken)
    {
        CheckedByLastRun = checkedItems ?? 0;
        await LoadAsync(cancellationToken);
    }

    /// <summary>Runs the platform text check over the pending queue.</summary>
    public async Task<IActionResult> OnPostCheckAsync(CancellationToken cancellationToken)
    {
        var checkedItems = await ContentModerationCheck.RunAsync(db, cancellationToken);
        return RedirectToPage("/Test/Moderation", new { checkedItems });
    }

    /// <summary>The moderator approves the item.</summary>
    public async Task<IActionResult> OnPostApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.ModerationItems.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (item is not null && item.Status == ModerationItemStatus.Pending)
        {
            item.Approve(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Moderation");
    }

    /// <summary>The moderator rejects the item.</summary>
    public async Task<IActionResult> OnPostRejectAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await db.ModerationItems.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (item is not null && item.Status == ModerationItemStatus.Pending)
        {
            item.Reject(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Moderation");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Items = await db.ModerationItems
            .OrderBy(item => item.Status)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        PendingCount = await db.ModerationItems.CountAsync(item => item.Status == ModerationItemStatus.Pending, cancellationToken);
    }
}
