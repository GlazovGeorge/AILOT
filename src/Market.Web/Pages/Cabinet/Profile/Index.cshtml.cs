using System.Security.Claims;
using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Web.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages.Cabinet.Profile;

public class IndexModel(
    ISellerProfileService profileService, ISellerTelegramLinkService telegramLinkService,
    IOptions<MediaOptions> mediaOptions, IOptions<ImageProcessingOptions> imageProcessingOptions)
    : PageModel
{
    [BindProperty]
    public ProfileInputModel Input { get; set; } = new();

    public string Slug { get; private set; } = string.Empty;

    public string? LogoPath { get; private set; }

    [BindProperty]
    public IFormFile? LogoFile { get; set; }

    public bool TelegramLinked { get; private set; }

    public string? TelegramPendingCode { get; private set; }

    public DateTime? TelegramPendingCodeExpiresAtUtc { get; private set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    [TempData]
    public string? StatusMessage { get; set; }

    /// <summary>Диплинк только что выпущенного кода — виден один раз, следующий заход его не помнит.</summary>
    [TempData]
    public string? TelegramDeepLink { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var profile = await profileService.GetAsync(CurrentUserId, cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        Slug = profile.Slug;
        LogoPath = profile.LogoPath;
        Input = new ProfileInputModel
        {
            Name = profile.Name,
            Description = profile.Description,
            PaymentTerms = profile.PaymentTerms,
            DeliveryTerms = profile.DeliveryTerms,
            RowVersion = profile.RowVersion,
        };

        await LoadTelegramStatusAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostGenerateTelegramCodeAsync(CancellationToken cancellationToken)
    {
        // Диплинк — только настоящая ссылка на бота; без имени бота показываем сам код текстом,
        // не подсовываем его в href, где он выглядел бы ссылкой, но никуда не вёл.
        var code = await telegramLinkService.IssueLinkCodeAsync(CurrentUserId, cancellationToken);
        if (code is not null)
        {
            TelegramDeepLink = code.DeepLink;
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUnlinkTelegramAsync(CancellationToken cancellationToken)
    {
        await telegramLinkService.UnlinkAsync(CurrentUserId, cancellationToken);
        StatusMessage = "Telegram отвязан.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUploadLogoAsync(CancellationToken cancellationToken)
    {
        if (LogoFile is null || LogoFile.Length == 0)
        {
            ErrorMessage = "Выберите файл логотипа.";
            return RedirectToPage();
        }

        var maxBytes = imageProcessingOptions.Value.MaxUploadBytes;
        if (LogoFile.Length > maxBytes)
        {
            ErrorMessage = $"Файл больше {maxBytes / (1024 * 1024)} МБ.";
            return RedirectToPage();
        }

        using var stream = new MemoryStream();
        await LogoFile.CopyToAsync(stream, cancellationToken);

        var result = await profileService.UploadLogoAsync(CurrentUserId, stream.ToArray(), mediaOptions.Value.ImagesRoot, cancellationToken);
        if (result.Outcome == SellerProfileOutcome.NotFound)
        {
            return NotFound();
        }

        ErrorMessage = result.Outcome == SellerProfileOutcome.Success ? null : string.Join(" ", result.Errors);
        StatusMessage = result.Outcome == SellerProfileOutcome.Success ? "Логотип загружен." : null;
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveLogoAsync(CancellationToken cancellationToken)
    {
        var result = await profileService.RemoveLogoAsync(CurrentUserId, mediaOptions.Value.ImagesRoot, cancellationToken);
        if (result.Outcome == SellerProfileOutcome.NotFound)
        {
            return NotFound();
        }

        StatusMessage = "Логотип удалён.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await profileService.UpdateAsync(
            CurrentUserId,
            new SellerProfileInput(
                Input.Name ?? string.Empty, Input.Description ?? string.Empty,
                Input.PaymentTerms ?? string.Empty, Input.DeliveryTerms ?? string.Empty),
            Input.RowVersion, cancellationToken);

        if (result.Outcome == SellerProfileOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == SellerProfileOutcome.Conflict)
        {
            ErrorMessage = "Запись изменена другим пользователем — проверьте значения ниже и сохраните ещё раз.";

            // Показываем текущую (серверную) версию токена для повторного сохранения — введённое
            // пользователем остаётся в форме. ModelState.Remove обязателен (та же ловушка,
            // что в кабинете товара и карточке категорий консоли).
            var current = await profileService.GetAsync(CurrentUserId, cancellationToken);
            if (current is not null)
            {
                Slug = current.Slug;
                LogoPath = current.LogoPath;
                Input.RowVersion = current.RowVersion;
                ModelState.Remove("Input.RowVersion");
            }

            await LoadTelegramStatusAsync(cancellationToken);
            return Page();
        }

        if (result.Outcome != SellerProfileOutcome.Success)
        {
            ErrorMessage = string.Join(" ", result.Errors);
            var profile = await profileService.GetAsync(CurrentUserId, cancellationToken);
            Slug = profile?.Slug ?? string.Empty;
            LogoPath = profile?.LogoPath;
            await LoadTelegramStatusAsync(cancellationToken);
            return Page();
        }

        StatusMessage = "Профиль сохранён.";
        return RedirectToPage();
    }

    private async Task LoadTelegramStatusAsync(CancellationToken cancellationToken)
    {
        var status = await telegramLinkService.GetStatusAsync(CurrentUserId, cancellationToken);
        if (status is null)
        {
            return;
        }

        TelegramLinked = status.Linked;
        TelegramPendingCode = status.PendingCode;
        TelegramPendingCodeExpiresAtUtc = status.PendingCodeExpiresAtUtc;
    }

    private string CurrentUserId => User.FindFirst(ClaimTypes.NameIdentifier)!.Value;

    public sealed class ProfileInputModel
    {
        public string? Name { get; set; }

        public string? Description { get; set; }

        public string? PaymentTerms { get; set; }

        public string? DeliveryTerms { get; set; }

        public uint RowVersion { get; set; }
    }
}
