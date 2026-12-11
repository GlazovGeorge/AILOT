using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Cabinet.Products;

public class ImagesModel(
    IProductImageAdminService imageAdmin, IOptions<MediaOptions> mediaOptions,
    IOptions<ImageProcessingOptions> imageOptions)
    : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public List<IFormFile> Files { get; set; } = [];

    public ProductImagesView View { get; private set; } = new(0, string.Empty, []);

    public int MaxUploadMb { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var view = await imageAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
        if (view is null)
        {
            return NotFound();
        }

        View = view;
        MaxUploadMb = (int)(imageOptions.Value.MaxUploadBytes / (1024 * 1024));
        return Page();
    }

    public async Task<IActionResult> OnPostUploadAsync(CancellationToken cancellationToken)
    {
        var maxBytes = imageOptions.Value.MaxUploadBytes;
        var oversized = Files.Where(f => f.Length > maxBytes).Select(f => f.FileName).ToList();
        if (oversized.Count > 0)
        {
            var maxMb = maxBytes / (1024 * 1024);
            ErrorMessage = string.Join(" ", oversized.Select(name => $"Файл «{name}» больше {maxMb} МБ."));
            return RedirectToPage(new { id = Id });
        }

        var contents = new List<UploadedImageContent>(Files.Count);
        foreach (var file in Files.Where(f => f.Length > 0))
        {
            using var stream = new MemoryStream();
            await file.CopyToAsync(stream, cancellationToken);
            contents.Add(new UploadedImageContent(file.FileName, stream.ToArray()));
        }

        var result = await imageAdmin.UploadAsync(CurrentUserId, Id, contents, mediaOptions.Value.ImagesRoot, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int imageId, CancellationToken cancellationToken)
    {
        var result = await imageAdmin.MoveUpAsync(CurrentUserId, Id, imageId, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int imageId, CancellationToken cancellationToken)
    {
        var result = await imageAdmin.MoveDownAsync(CurrentUserId, Id, imageId, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int imageId, CancellationToken cancellationToken)
    {
        var result = await imageAdmin.DeleteAsync(CurrentUserId, Id, imageId, mediaOptions.Value.ImagesRoot, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    private async Task<IActionResult> ApplyResultAsync(ProductImageOperationResult result, CancellationToken cancellationToken)
    {
        if (result.Outcome == ProductImageOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductImageOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
