using Ailot.Application;
using Ailot.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>Step 1: the visitor names the company; the engine identifies it and starts a session.</summary>
public sealed class IndexModel(ICompanyAnalysisService analyses) : PageModel
{
    /// <summary>What the visitor typed: site, name or tax number.</summary>
    [BindProperty]
    public string Query { get; set; } = string.Empty;

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(Query))
        {
            ModelState.AddModelError(nameof(Query), "Введите сайт, название или ИНН компании.");
            return Page();
        }

        var input = CompanyInputParser.Parse(Query);
        try
        {
            var id = await analyses.IdentifyAsync(input, cancellationToken);
            return RedirectToPage("/Test/Session", new { id });
        }
        catch (InvalidOperationException exception)
        {
            // The engine reports its own missing configuration (search or model gateway) as a sentence
            // for the visitor; the screen shows it instead of a 500.
            ModelState.AddModelError(string.Empty, exception.Message);
            return Page();
        }
    }
}
