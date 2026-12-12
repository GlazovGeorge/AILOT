using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// AI generator of the technical task: builds the draft from the saved task brief, lets the operator edit
/// the text and saves it back to the draft. The AI model is not connected, the text is a transparent
/// template over the brief.
/// </summary>
public sealed class TzModel(AilotDbContext db) : PageModel
{
    /// <summary>Saved task drafts.</summary>
    public IReadOnlyList<TaskDraft> Drafts { get; private set; } = [];

    /// <summary>Chosen draft.</summary>
    public TaskDraft? Current { get; private set; }

    /// <summary>Identifier of the chosen draft.</summary>
    [BindProperty]
    public string SelectedDraftId { get; set; } = string.Empty;

    /// <summary>Technical task text: generated, editable and saved.</summary>
    [BindProperty]
    public string TzText { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(Guid? draftId, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        Current = draftId is { } id
            ? Drafts.FirstOrDefault(draft => draft.Id == id)
            : Drafts.FirstOrDefault();
        if (Current is not null)
        {
            SelectedDraftId = Current.Id.ToString();
            TzText = Current.TzText ?? TzGenerator.Generate(Current);
        }
    }

    /// <summary>Generates the technical task draft from the brief.</summary>
    public async Task<IActionResult> OnPostGenerateAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedDraftId, out var draftId))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите черновик задачи.";
            return Page();
        }

        var draft = await db.TaskDrafts.FirstOrDefaultAsync(item => item.Id == draftId, cancellationToken);
        if (draft is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Черновик не найден.";
            return Page();
        }

        await LoadAsync(cancellationToken);
        Current = draft;
        TzText = TzGenerator.Generate(draft);
        return Page();
    }

    /// <summary>Saves the edited technical task to the draft.</summary>
    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(SelectedDraftId, out var draftId))
        {
            await LoadAsync(cancellationToken);
            Error = "Выберите черновик задачи.";
            return Page();
        }

        var draft = await db.TaskDrafts.FirstOrDefaultAsync(item => item.Id == draftId, cancellationToken);
        if (draft is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Черновик не найден.";
            return Page();
        }

        try
        {
            draft.SaveTz(TzText, DateTime.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ArgumentException error)
        {
            await LoadAsync(cancellationToken);
            Current = draft;
            Error = error.Message;
            return Page();
        }

        return RedirectToPage("/Test/Tz", new { draftId = draft.Id });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Drafts = await db.TaskDrafts
            .OrderByDescending(draft => draft.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
    }
}
