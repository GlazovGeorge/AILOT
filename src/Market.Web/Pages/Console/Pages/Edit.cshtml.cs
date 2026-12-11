using System.Security.Claims;
using Market.Application;
using Market.Domain;
using Market.Web.ConsoleShell;
using Market.Web.Options;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Pages;

[ConsolePermission(ConsolePermissions.PagesEdit)]
public class EditModel(IInfoPageAdminService infoPageAdmin, IConsoleAccess consoleAccess, IOptionsSnapshot<SiteOptions> site) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public SeoInputModel Seo { get; set; } = new();

    public string PageTitle { get; private set; } = string.Empty;

    public string ActiveTab { get; private set; } = "general";

    public SeoSnippetViewModel? SeoPreview { get; private set; }

    public bool HasAccess { get; private set; } = true;

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool IsConflict { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, string? tab, CancellationToken cancellationToken)
    {
        HasAccess = await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.PagesEdit, cancellationToken);
        if (!HasAccess)
        {
            return Page();
        }

        var page = await infoPageAdmin.GetAsync(id, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        ActiveTab = tab == "seo" ? "seo" : "general";
        Apply(page);
        Input = new InputModel
        {
            Id = page.Id,
            Title = page.Title,
            Slug = page.Slug,
            Content = page.ContentHtml,
            IsActive = page.IsActive,
            RowVersion = page.RowVersion,
        };
        Seo = new SeoInputModel
        {
            Id = page.Id,
            Title = page.SeoTitle,
            H1 = page.SeoH1,
            Description = page.SeoDescription,
            RowVersion = page.RowVersion,
        };
        return Page();
    }

    public async Task<IActionResult> OnPostSeoAsync(CancellationToken cancellationToken)
    {
        if (!await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.PagesEdit, cancellationToken))
        {
            return Forbid();
        }

        HasAccess = true;
        ActiveTab = "seo";
        var result = await infoPageAdmin.UpdateSeoAsync(
            Seo.Id, new SeoInput(Seo.Title, Seo.H1, Seo.Description), Seo.RowVersion, cancellationToken);
        if (result.Succeeded)
        {
            return RedirectToPage("./Edit", new { id = Seo.Id, tab = "seo" });
        }

        Errors = result.Errors;
        IsConflict = result.Conflict;
        var current = await infoPageAdmin.GetAsync(Seo.Id, cancellationToken);
        if (current is not null)
        {
            Apply(current);
            Input.Slug = current.Slug;
            if (result.Conflict)
            {
                Seo.RowVersion = current.RowVersion;
                ModelState.Remove("Seo.RowVersion");
            }
        }

        return Page();
    }

    private void Apply(InfoPageAdminItem page)
    {
        PageTitle = page.Title;
        var snippet = SeoFormulas.Resolve(
            new SeoFields(page.SeoTitle, page.SeoH1, page.SeoDescription),
            page.Title,
            SeoFormulas.PageDescription(page.ContentHtml),
            page.Title);
        SeoPreview = new SeoSnippetViewModel(snippet, site.Value.BrandName);
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        if (!await consoleAccess.HasAsync(CurrentUserId, ConsolePermissions.PagesEdit, cancellationToken))
        {
            return Forbid();
        }

        HasAccess = true;
        var result = await infoPageAdmin.UpdateAsync(
            Input.Id, Input.Title ?? string.Empty, Input.Slug ?? string.Empty, Input.Content ?? string.Empty,
            Input.IsActive, Input.RowVersion, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            IsConflict = result.Conflict;
            PageTitle = Input.Title ?? string.Empty;

            if (result.Conflict)
            {
                var current = await infoPageAdmin.GetAsync(Input.Id, cancellationToken);
                if (current is not null)
                {
                    Input.RowVersion = current.RowVersion;
                    ModelState.Remove("Input.RowVersion");
                }
            }

            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = Input.Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class InputModel
    {
        public int Id { get; set; }

        public string? Title { get; set; }

        public string? Slug { get; set; }

        public string? Content { get; set; }

        public bool IsActive { get; set; }

        public uint RowVersion { get; set; }
    }

    public sealed class SeoInputModel
    {
        public int Id { get; set; }

        public string? Title { get; set; }

        public string? H1 { get; set; }

        public string? Description { get; set; }

        public uint RowVersion { get; set; }
    }
}
