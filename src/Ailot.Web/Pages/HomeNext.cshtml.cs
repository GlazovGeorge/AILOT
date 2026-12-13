using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages;

/// <summary>The original design preview address now leads to the canonical redesigned home.</summary>
public sealed class HomeNextModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");
}
