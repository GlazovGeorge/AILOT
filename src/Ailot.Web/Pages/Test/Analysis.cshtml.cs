using Ailot.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Step 3: the background research progress, polled by the screen.</summary>
public sealed class AnalysisModel(ICompanyAnalysisService analyses) : PageModel
{
    /// <summary>Session state; <c>null</c> when the session is gone or expired.</summary>
    public CompanyAnalysisView? Analysis { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Analysis = await analyses.GetAsync(id, cancellationToken);
        return Analysis is null ? NotFound() : Page();
    }

    /// <summary>Polled state for the progress screen.</summary>
    public async Task<IActionResult> OnGetStateAsync(Guid id, CancellationToken cancellationToken)
    {
        var analysis = await analyses.GetAsync(id, cancellationToken);
        if (analysis is null)
        {
            return NotFound();
        }

        return new JsonResult(new
        {
            status = analysis.Status.ToString(),
            progress = analysis.Progress,
            error = analysis.Error
        });
    }
}
