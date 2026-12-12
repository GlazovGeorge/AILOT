using Ailot.Domain;
using Ailot.Infrastructure.Catalog;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Meeting transcript and summary: the text of the meeting yields the decisions and the next steps, and
/// the steps can be turned into the task draft in one move. The speech model is not connected, the
/// extraction is a transparent keyword pass over the text.
/// </summary>
public sealed class TranscriptModel(AilotDbContext db) : PageModel
{
    /// <summary>Saved transcripts.</summary>
    public IReadOnlyList<MeetingTranscript> Transcripts { get; private set; } = [];

    /// <summary>Last analyzed transcript.</summary>
    public MeetingTranscript? Current { get; private set; }

    /// <summary>Summary of the last extraction.</summary>
    public Ailot.Domain.MeetingSummary? Summary { get; private set; }

    /// <summary>Title of the meeting.</summary>
    [BindProperty]
    public string MeetingTitle { get; set; } = "Звонок с заказчиком: ИИ-ассистент для поддержки";

    /// <summary>Text of the meeting.</summary>
    [BindProperty]
    public string TranscriptInput { get; set; } = string.Empty;

    /// <summary>Last error of the screen.</summary>
    public string? Error { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (Current is not null)
        {
            Summary = MeetingSummarizer.Extract(Current.Transcript);
        }
    }

    /// <summary>Extracts the summary of the meeting and stores the transcript.</summary>
    public async Task<IActionResult> OnPostAnalyzeAsync(CancellationToken cancellationToken)
    {
        try
        {
            var transcript = new MeetingTranscript(MeetingTitle, TranscriptInput, DateTime.UtcNow);
            var summary = MeetingSummarizer.Extract(TranscriptInput);
            transcript.SetSummary(summary.Text);
            db.MeetingTranscripts.Add(transcript);
            await db.SaveChangesAsync(cancellationToken);

            Current = transcript;
            Summary = summary;
            await LoadAsync(cancellationToken);
            return Page();
        }
        catch (ArgumentException error)
        {
            Error = error.Message;
            await LoadAsync(cancellationToken);
            return Page();
        }
    }

    /// <summary>Turns the next steps of the meeting into the task draft.</summary>
    public async Task<IActionResult> OnPostCreateTaskAsync(Guid transcriptId, CancellationToken cancellationToken)
    {
        var transcript = await db.MeetingTranscripts.FirstOrDefaultAsync(item => item.Id == transcriptId, cancellationToken);
        if (transcript is null)
        {
            await LoadAsync(cancellationToken);
            Error = "Встреча не найдена.";
            return Page();
        }

        if (transcript.TaskDraftId is not null)
        {
            return RedirectToPage("/Test/Transcript");
        }

        var summary = MeetingSummarizer.Extract(transcript.Transcript);
        var draft = new TaskDraft(
            transcript.Title,
            summary.Decisions.Count == 0 ? "Решения встречи не зафиксированы." : string.Join('\n', summary.Decisions),
            summary.Steps.Count == 0 ? "Следующие шаги встречи не зафиксированы." : string.Join('\n', summary.Steps),
            "Задача собрана из транскрипта встречи.",
            null,
            DateTime.UtcNow);
        db.TaskDrafts.Add(draft);
        transcript.LinkTask(draft.Id);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage("/Test/Tz", new { draftId = draft.Id });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Transcripts = await db.MeetingTranscripts
            .OrderByDescending(transcript => transcript.CreatedAtUtc)
            .Take(20)
            .ToListAsync(cancellationToken);
        Current ??= Transcripts.FirstOrDefault();
    }
}
