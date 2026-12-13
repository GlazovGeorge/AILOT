using Ailot.Web.Demo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Ailot.Web.Pages.Demo;

public sealed class IndexModel : PageModel
{
    public DemoCatalog.Screen? Screen { get; private set; }
    public DemoCatalog.Group? SelectedGroup { get; private set; }

    public IActionResult OnGet(string? screen, string? role)
    {
        Screen = DemoCatalog.Find(screen);
        if (!string.IsNullOrWhiteSpace(screen) && Screen is null) return NotFound();
        SelectedGroup = DemoCatalog.FindGroup(Screen?.Group ?? role);
        ViewData["Title"] = Screen?.Title ?? "Возможности платформы";
        ViewData["Description"] = "Демонстрационные сценарии AILOT на условных данных.";
        Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        return Page();
    }
}
