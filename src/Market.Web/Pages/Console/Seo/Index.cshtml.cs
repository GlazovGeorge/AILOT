using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Market.Web.Options;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Seo;

[ConsolePermission(ConsolePermissions.SeoEdit)]
public class IndexModel(ISeoRouteAdminService seoRoutes, IConsoleAccess consoleAccess, IOptionsSnapshot<SiteOptions> site) : PageModel
{
    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<RouteRow> Rows { get; private set; } = [];

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        HasAccess = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.SeoEdit, cancellationToken);
        if (!HasAccess)
        {
            return;
        }

        var items = await seoRoutes.ListAsync(cancellationToken);
        Rows = items
            .Select(item =>
            {
                var seo = new SeoFields(item.Title, item.H1, item.Description);
                var snippet = SeoFormulas.Resolve(
                    seo, RouteSeo.DefaultTitle(item.Route), "формула страницы", RouteSeo.DefaultH1(item.Route));
                return new RouteRow(item, new SeoSnippetViewModel(snippet, site.Value.BrandName));
            })
            .ToList();
    }

    public async Task<IActionResult> OnPostAsync(string route, string? title, string? h1, string? description, CancellationToken cancellationToken)
    {
        var result = await seoRoutes.UpdateAsync(
            route, new SeoInput(title, h1, description), CurrentUserId, ActingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            ErrorMessage = $"{route}: {string.Join(" ", result.Errors)}";
        }

        return RedirectToPage("./Index");
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    private string ActingUserName => User.Identity?.Name ?? CurrentUserId;

    public sealed record RouteRow(SeoRouteAdminItem Item, SeoSnippetViewModel Preview);
}
