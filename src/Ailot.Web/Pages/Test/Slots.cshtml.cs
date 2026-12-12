using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Calendar of the executor slots: a demo or an interview at a fixed time. The customer books a free
/// slot from the executor card; the booking is visible to both sides in the same calendar.
/// </summary>
public sealed class SlotsModel(AilotDbContext db) : PageModel
{
    /// <summary>Slots grouped by the executor, soonest first.</summary>
    public IReadOnlyList<ExecutorSlots> Executors { get; private set; } = [];

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    /// <summary>Slots of one executor.</summary>
    public sealed record ExecutorSlots(string ExecutorName, IReadOnlyList<DemoSlot> Slots);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    /// <summary>Books a free slot for the customer.</summary>
    public async Task<IActionResult> OnPostBookAsync(Guid id, string customerName, CancellationToken cancellationToken)
    {
        var slot = await db.DemoSlots.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (slot is not null)
        {
            try
            {
                slot.Book(customerName, DateTime.UtcNow);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (ArgumentException error)
            {
                Error = error.Message;
            }
            catch (InvalidOperationException error)
            {
                Error = error.Message;
            }
        }

        if (Error is not null)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        return RedirectToPage("/Test/Slots");
    }

    /// <summary>Cancels the booking and frees the slot.</summary>
    public async Task<IActionResult> OnPostCancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var slot = await db.DemoSlots.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (slot is not null && slot.Status == DemoSlotStatus.Booked)
        {
            slot.Cancel();
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Slots");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var slots = await db.DemoSlots
            .OrderBy(slot => slot.StartsAtUtc)
            .ToListAsync(cancellationToken);
        Executors = slots
            .GroupBy(slot => slot.ExecutorName)
            .OrderBy(group => group.Key)
            .Select(group => new ExecutorSlots(group.Key, group.ToList()))
            .ToList();
    }
}
