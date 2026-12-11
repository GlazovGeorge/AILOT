using Market.Application;
using Market.Domain;
using Market.Web.Caching;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "InfoPage")]
public class InfoPageModel(IInfoPageQueries infoPages) : PageModel
{
    public InfoPage Item { get; private set; } = null!;

    public string H1 { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken cancellationToken)
    {
        var page = await infoPages.GetActiveAsync(slug, cancellationToken);
        if (page is null)
        {
            return NotFound();
        }

        Item = page;
        HttpContext.AddCacheTag($"page:{page.Slug.Value}");

        var snippet = SeoFormulas.Resolve(page.Seo, page.Title, SeoFormulas.PageDescription(page.Content), page.Title);
        ViewData["Title"] = snippet.Title;
        ViewData["Description"] = snippet.Description;
        H1 = snippet.H1;
        return Page();
    }
}
