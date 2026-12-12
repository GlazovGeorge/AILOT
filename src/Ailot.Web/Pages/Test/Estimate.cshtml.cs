using Ailot.Infrastructure.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Test;

/// <summary>
/// Budget and term estimate by the task brief: the transparent heuristic of the prototype shows the
/// price range and the term range and names every assumption behind them.
/// </summary>
public sealed class EstimateModel : PageModel
{
    /// <summary>Brief text of the task.</summary>
    [BindProperty]
    public string BriefInput { get; set; } = string.Empty;

    /// <summary>Estimate of the last submitted brief.</summary>
    public BriefEstimator.Estimation? Result { get; private set; }

    public void OnGet() => BriefInput = "Нужен ассистент для отдела продаж: интеграция с 1С и телефонией, отчёты, персональные данные клиентов.";

    /// <summary>Estimates the budget and the term of the brief.</summary>
    public IActionResult OnPost()
    {
        if (string.IsNullOrWhiteSpace(BriefInput))
        {
            Result = null;
            return Page();
        }

        Result = BriefEstimator.Estimate(BriefInput);
        return Page();
    }
}
