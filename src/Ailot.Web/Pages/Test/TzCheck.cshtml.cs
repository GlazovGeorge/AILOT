using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// AI check of the technical task for completeness: the checklist finds the missing sections, the vague
/// wording and the missing KPI and term. The AI model is not connected, the check is transparent.
/// </summary>
public sealed class TzCheckModel(AilotDbContext db) : PageModel
{
    /// <summary>Drafts with a saved technical task.</summary>
    public IReadOnlyList<TaskDraft> Drafts { get; private set; } = [];

    /// <summary>Technical task text under check.</summary>
    [BindProperty]
    public string TzInput { get; set; } = string.Empty;

    /// <summary>Chosen draft for the prefill.</summary>
    public Guid? CurrentDraftId { get; private set; }

    /// <summary>Report of the last check.</summary>
    public TzChecker.Report? Report { get; private set; }

    public async Task OnGetAsync(Guid? draftId, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var draft = draftId is { } id
            ? Drafts.FirstOrDefault(item => item.Id == id)
            : Drafts.FirstOrDefault();
        if (draft is not null)
        {
            CurrentDraftId = draft.Id;
            TzInput = draft.TzText ?? string.Empty;
        }
    }

    /// <summary>Checks the technical task text.</summary>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        Report = TzChecker.Check(TzInput);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Drafts = await db.TaskDrafts
            .Where(draft => draft.TzText != null)
            .OrderByDescending(draft => draft.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        if (Drafts.Count == 0)
        {
            Drafts = await db.TaskDrafts
                .OrderByDescending(draft => draft.CreatedAtUtc)
                .Take(20)
                .ToListAsync(cancellationToken);
        }
    }
}
