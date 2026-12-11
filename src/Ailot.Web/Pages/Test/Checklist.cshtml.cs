using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Checklist lead magnet: the result is exchanged for a contact.</summary>
public sealed class ChecklistModel(AilotDbContext db) : PageModel
{
    /// <summary>Contact mail left for the checklist result.</summary>
    [BindProperty]
    public string Email { get; set; } = string.Empty;

    /// <summary>True after the contact was stored.</summary>
    public bool Saved { get; private set; }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@', StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(Email), "Проверьте почту.");
            return Page();
        }

        db.Leads.Add(new Lead(Email, "checklist", DateTime.UtcNow));
        await db.SaveChangesAsync(cancellationToken);
        Saved = true;
        return Page();
    }
}
