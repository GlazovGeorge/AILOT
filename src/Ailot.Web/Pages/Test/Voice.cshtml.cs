using Ailot.Infrastructure.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Voice input of the task description: the browser speech recognition fills the brief, the demo button
/// inserts a sample record for the demonstration, the brief is estimated by the same heuristic as the
/// manual input.
/// </summary>
public sealed class VoiceModel : PageModel
{
    /// <summary>Brief text filled by voice or by hand.</summary>
    [BindProperty]
    public string VoiceText { get; set; } = string.Empty;

    /// <summary>Estimate of the brief, if submitted.</summary>
    public BriefEstimator.Estimation? Result { get; private set; }

    /// <summary>Estimates the brief filled by voice.</summary>
    public IActionResult OnPostEstimate()
    {
        if (!string.IsNullOrWhiteSpace(VoiceText))
        {
            Result = BriefEstimator.Estimate(VoiceText);
        }

        return Page();
    }
}
