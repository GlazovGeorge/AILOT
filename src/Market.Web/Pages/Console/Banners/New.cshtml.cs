using System.Security.Claims;
using Market.Application;
using Market.Web.ConsoleShell;
using Market.Web.Formatting;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Console.Banners;

[ConsolePermission(ConsolePermissions.PromoEdit)]
public class NewModel(
    IBannerAdminService bannerAdmin, ICatalogQueries catalogQueries, ISellerQueries sellerQueries,
    IInfoPageQueries infoPageQueries, IOptions<MediaOptions> mediaOptions)
    : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Image { get; set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Name)> CategoryOptions { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Name)> SellerOptions { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Title)> PageOptions { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadOptionsAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        await LoadOptionsAsync(cancellationToken);

        if (Image is null || Image.Length == 0)
        {
            Errors = ["Выберите изображение баннера."];
            return Page();
        }

        using var stream = new MemoryStream();
        await Image.CopyToAsync(stream, cancellationToken);

        var (linkUrl, isExternal) = ResolveLink();
        var input = new BannerInput(
            Input.Title, Input.Subtitle ?? string.Empty, Input.Alt, linkUrl, isExternal,
            Input.ShowFrom?.ToUtc(), Input.ShowTo?.ToUtc());

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await bannerAdmin.CreateAsync(
            input, stream.ToArray(), Image.FileName, mediaOptions.Value.ImagesRoot, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close"
            ? RedirectToPage("./Index")
            : RedirectToPage("./Edit", new { id = result.CreatedId });
    }

    private (string LinkUrl, bool IsExternal) ResolveLink() => Input.LinkType switch
    {
        "external" => (Input.ExternalUrl ?? string.Empty, true),
        "category" => (string.IsNullOrEmpty(Input.CategorySlug) ? string.Empty : $"/category/{Input.CategorySlug}", false),
        "seller" => (string.IsNullOrEmpty(Input.SellerSlug) ? string.Empty : $"/seller/{Input.SellerSlug}", false),
        "page" => (string.IsNullOrEmpty(Input.PageSlug) ? string.Empty : $"/page/{Input.PageSlug}", false),
        _ => (string.Empty, false),
    };

    private async Task LoadOptionsAsync(CancellationToken cancellationToken)
    {
        var categories = await catalogQueries.GetCategoriesAsync(cancellationToken);
        CategoryOptions = categories.Select(c => (c.Slug.Value, c.Name)).ToList();

        var sellers = await sellerQueries.GetActiveSellersAsync(cancellationToken);
        SellerOptions = sellers.Select(s => (s.Seller.Slug.Value, s.Seller.Name)).ToList();

        var pages = await infoPageQueries.GetActiveNavItemsAsync(cancellationToken);
        PageOptions = pages.Select(p => (p.Slug, p.Title)).ToList();
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class InputModel
    {
        public string Title { get; set; } = string.Empty;

        public string? Subtitle { get; set; }

        public string Alt { get; set; } = string.Empty;

        public string LinkType { get; set; } = "none";

        public string? ExternalUrl { get; set; }

        public string? CategorySlug { get; set; }

        public string? SellerSlug { get; set; }

        public string? PageSlug { get; set; }

        public DateTime? ShowFrom { get; set; }

        public DateTime? ShowTo { get; set; }
    }
}
