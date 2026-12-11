using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>Cabinet of a starting specialist: micro-tasks with a mentor's acceptance.</summary>
public sealed class JuniorModel(AilotDbContext db) : PageModel
{
    /// <summary>Micro-tasks of the platform, newest first.</summary>
    public IReadOnlyList<MicroTask> Tasks { get; private set; } = [];

    /// <summary>Confirmed cases of the platform, newest first — the starting specialist's profile record.</summary>
    public IReadOnlyList<ConfirmedCase> Cases { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Tasks = await db.MicroTasks.OrderByDescending(t => t.CreatedAtUtc).ToListAsync(cancellationToken);
        Cases = await db.ConfirmedCases.OrderByDescending(c => c.CreatedAtUtc).Take(5).ToListAsync(cancellationToken);
    }

    /// <summary>The specialist takes a free task into work.</summary>
    public async Task<IActionResult> OnPostTakeAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await db.MicroTasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is not null && task.Status == MicroTaskStatus.Free)
        {
            task.Take("Аня Крылова", DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Junior");
    }

    /// <summary>The specialist sends the work to the mentor.</summary>
    public async Task<IActionResult> OnPostSubmitAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await db.MicroTasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is not null && task.Status is MicroTaskStatus.Work or MicroTaskStatus.Returned)
        {
            task.Submit(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Junior");
    }

    /// <summary>The mentor accepts the work.</summary>
    public async Task<IActionResult> OnPostAcceptAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await db.MicroTasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is not null && task.Status == MicroTaskStatus.Review)
        {
            task.Accept(DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Junior");
    }

    /// <summary>The mentor returns the work with a comment.</summary>
    public async Task<IActionResult> OnPostReturnAsync(Guid id, string? comment, CancellationToken cancellationToken)
    {
        var task = await db.MicroTasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (task is not null && task.Status == MicroTaskStatus.Review && !string.IsNullOrWhiteSpace(comment))
        {
            task.Return(comment, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }

        return RedirectToPage("/Test/Junior");
    }

    /// <summary>Pill modifier for a task status.</summary>
    public static string StatusCss(MicroTaskStatus status) => status switch
    {
        MicroTaskStatus.Free => "sys-st-gray",
        MicroTaskStatus.Work => "sys-st-run",
        MicroTaskStatus.Review => "sys-st-amber",
        MicroTaskStatus.Done => "sys-st-ok",
        _ => "sys-st-bad",
    };

    /// <summary>Human label of a task status.</summary>
    public static string StatusLabel(MicroTaskStatus status) => status switch
    {
        MicroTaskStatus.Free => "Свободна",
        MicroTaskStatus.Work => "В работе",
        MicroTaskStatus.Review => "На приёмке",
        MicroTaskStatus.Done => "Принята",
        _ => "Возвращена",
    };
}
