using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Cabinet.Products;

public class DocumentsModel(
    IProductDocumentAdminService documentAdmin, IOptions<MediaOptions> mediaOptions,
    IOptions<ImageProcessingOptions> imageOptions)
    : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public string? Title { get; set; }

    [BindProperty]
    public IFormFile? DocumentFile { get; set; }

    public ProductDocumentsView View { get; private set; } = new(0, string.Empty, []);

    public int MaxUploadMb { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var view = await documentAdmin.GetAsync(CurrentUserId, Id, cancellationToken);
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
        if (DocumentFile is null || DocumentFile.Length == 0)
        {
            ErrorMessage = "Выберите файл.";
            return RedirectToPage(new { id = Id });
        }

        using var stream = new MemoryStream();
        await DocumentFile.CopyToAsync(stream, cancellationToken);

        var result = await documentAdmin.UploadAsync(
            CurrentUserId, Id, Title ?? string.Empty, stream.ToArray(), mediaOptions.Value.ImagesRoot, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostMoveUpAsync(int documentId, CancellationToken cancellationToken)
    {
        var result = await documentAdmin.MoveUpAsync(CurrentUserId, Id, documentId, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostMoveDownAsync(int documentId, CancellationToken cancellationToken)
    {
        var result = await documentAdmin.MoveDownAsync(CurrentUserId, Id, documentId, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int documentId, CancellationToken cancellationToken)
    {
        var result = await documentAdmin.DeleteAsync(CurrentUserId, Id, documentId, mediaOptions.Value.ImagesRoot, cancellationToken);
        return await ApplyResultAsync(result, cancellationToken);
    }

    private async Task<IActionResult> ApplyResultAsync(ProductDocumentOperationResult result, CancellationToken cancellationToken)
    {
        if (result.Outcome == ProductDocumentOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome != ProductDocumentOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
        }

        return RedirectToPage(new { id = Id });
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;
}
