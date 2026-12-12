using Ailot.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Step 2: the visitor confirms which company the engine should research.</summary>
public sealed class SessionModel(ICompanyAnalysisService analyses) : PageModel
{
    /// <summary>Session state; <c>null</c> when the session is gone or expired.</summary>
    public CompanyAnalysisView? Analysis { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Analysis = await analyses.GetAsync(id, cancellationToken);
        return Analysis is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id, int candidateIndex, CancellationToken cancellationToken)
    {
        await analyses.ConfirmAsync(id, candidateIndex, cancellationToken);
        return RedirectToPage("/Test/Analysis", new { id });
    }
}
