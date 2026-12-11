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
public class EditModel(
    IBannerAdminService bannerAdmin, ICatalogQueries catalogQueries, ISellerQueries sellerQueries,
    IInfoPageQueries infoPageQueries, IOptions<MediaOptions> mediaOptions)
    : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Image { get; set; }

    public string CurrentImagePath { get; private set; } = string.Empty;

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Name)> CategoryOptions { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Name)> SellerOptions { get; private set; } = [];

    public IReadOnlyList<(string Slug, string Title)> PageOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var banner = await bannerAdmin.GetAsync(Id, cancellationToken);
        if (banner is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(cancellationToken);
        CurrentImagePath = banner.ImagePath;

        var (linkType, categorySlug, sellerSlug, pageSlug, externalUrl) = SplitLink(banner.LinkUrl, banner.IsExternal);
        Input = new InputModel
        {
            Title = banner.Title,
            Subtitle = banner.Subtitle,
            Alt = banner.Alt,
            LinkType = linkType,
            ExternalUrl = externalUrl,
            CategorySlug = categorySlug,
            SellerSlug = sellerSlug,
            PageSlug = pageSlug,
            ShowFrom = banner.ShowFromUtc?.ToProjectTime(),
            ShowTo = banner.ShowToUtc?.ToProjectTime(),
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string action, CancellationToken cancellationToken)
    {
        var banner = await bannerAdmin.GetAsync(Id, cancellationToken);
        if (banner is null)
        {
            return NotFound();
        }

        await LoadOptionsAsync(cancellationToken);
        CurrentImagePath = banner.ImagePath;

        byte[]? imageContent = null;
        var imageFileName = string.Empty;
        if (Image is { Length: > 0 })
        {
            using var stream = new MemoryStream();
            await Image.CopyToAsync(stream, cancellationToken);
            imageContent = stream.ToArray();
            imageFileName = Image.FileName;
        }

        var (linkUrl, isExternal) = ResolveLink();
        var input = new BannerInput(
            Input.Title, Input.Subtitle ?? string.Empty, Input.Alt, linkUrl, isExternal,
            Input.ShowFrom?.ToUtc(), Input.ShowTo?.ToUtc());

        var userId = CurrentUserId;
        var actingUserName = User.Identity?.Name ?? userId;
        var result = await bannerAdmin.UpdateAsync(
            Id, input, imageContent, imageFileName, mediaOptions.Value.ImagesRoot, userId, actingUserName, cancellationToken);
        if (!result.Succeeded)
        {
            Errors = result.Errors;
            return Page();
        }

        return action == "save-close" ? RedirectToPage("./Index") : RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostActivateAsync(CancellationToken cancellationToken)
    {
        await bannerAdmin.ActivateAsync(Id, CurrentUserId, User.Identity?.Name ?? CurrentUserId, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostDeactivateAsync(CancellationToken cancellationToken)
    {
        await bannerAdmin.DeactivateAsync(Id, CurrentUserId, User.Identity?.Name ?? CurrentUserId, cancellationToken);
        return RedirectToPage("./Edit", new { id = Id });
    }

    private (string LinkUrl, bool IsExternal) ResolveLink() => Input.LinkType switch
    {
        "external" => (Input.ExternalUrl ?? string.Empty, true),
        "category" => (string.IsNullOrEmpty(Input.CategorySlug) ? string.Empty : $"/category/{Input.CategorySlug}", false),
        "seller" => (string.IsNullOrEmpty(Input.SellerSlug) ? string.Empty : $"/seller/{Input.SellerSlug}", false),
        "page" => (string.IsNullOrEmpty(Input.PageSlug) ? string.Empty : $"/page/{Input.PageSlug}", false),
        _ => (string.Empty, false),
    };

    private static (string LinkType, string? CategorySlug, string? SellerSlug, string? PageSlug, string? ExternalUrl) SplitLink(
        string linkUrl, bool isExternal)
    {
        if (string.IsNullOrEmpty(linkUrl))
        {
            return ("none", null, null, null, null);
        }

        if (isExternal)
        {
            return ("external", null, null, null, linkUrl);
        }

        if (linkUrl.StartsWith("/category/", StringComparison.Ordinal))
        {
            return ("category", linkUrl["/category/".Length..], null, null, null);
        }

        if (linkUrl.StartsWith("/seller/", StringComparison.Ordinal))
        {
            return ("seller", null, linkUrl["/seller/".Length..], null, null);
        }

        if (linkUrl.StartsWith("/page/", StringComparison.Ordinal))
        {
            return ("page", null, null, linkUrl["/page/".Length..], null);
        }

        return ("none", null, null, null, null);
    }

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
