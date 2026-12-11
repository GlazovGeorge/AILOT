using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Draft task built from the checked problems; saving it leads to the executor matching.</summary>
public sealed class SolutionModel(AilotDbContext db) : PageModel
{
    /// <summary>Task wording, editable by the visitor.</summary>
    [BindProperty]
    public string Title { get; set; } = "Сократить время ответа клиенту и разгрузить менеджеров";

    /// <summary>Mail the draft link is sent to; optional.</summary>
    [BindProperty]
    public string? Email { get; set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            ModelState.AddModelError(nameof(Title), "Сформулируйте задачу.");
            return Page();
        }

        var draft = new TaskDraft(
            Title,
            "Заявки обрабатываются вручную\nМенеджеры тонут в типовых вопросах",
            "ИИ-обработка входящих заявок\nИИ-ответы на типовые вопросы",
            "140–220 тыс ₽/мес",
            Email,
            DateTime.UtcNow);
        db.TaskDrafts.Add(draft);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Test/Matching", new { draftId = draft.Id });
    }
}
