using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Step 4: the research result — company summary and the source-backed problems.</summary>
public sealed class ResultsModel(ICompanyAnalysisService analyses) : PageModel
{
    /// <summary>Session state; <c>null</c> when the session is gone or expired.</summary>
    public CompanyAnalysisView? Analysis { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Analysis = await analyses.GetAsync(id, cancellationToken);
        if (Analysis is null)
        {
            return NotFound();
        }

        // The result screen only exists after the research is done; a running session goes back to progress.
        return Analysis.Status != CompanyAnalysisStatus.Done
            ? RedirectToPage("/Test/Analysis", new { id })
            : Page();
    }
}
