using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Step 4: the research result — company summary, source-backed problems and matched solutions.</summary>
public sealed class ResultsModel(
    ICompanyAnalysisService analyses,
    ISolutionMatchingService matching) : PageModel
{
    /// <summary>Session state; <c>null</c> when the session is gone or expired.</summary>
    public CompanyAnalysisView? Analysis { get; private set; }

    /// <summary>Solutions matched to the found problems; <c>null</c> when matching is unavailable.</summary>
    public SolutionMatchResult? Matches { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        Analysis = await analyses.GetAsync(id, cancellationToken);
        if (Analysis is null)
        {
            return NotFound();
        }

        // The result screen only exists after the research is done; a running session goes back to progress.
        if (Analysis.Status != CompanyAnalysisStatus.Done)
        {
            return RedirectToPage("/Test/Analysis", new { id });
        }

        try
        {
            Matches = await matching.MatchForAnalysisAsync(id, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // Matching is an addition, not a gate: the result must render even when it fails.
            Matches = null;
        }

        return Page();
    }
}
