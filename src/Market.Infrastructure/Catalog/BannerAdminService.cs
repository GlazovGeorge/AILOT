using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IBannerAdminService"/>
internal sealed class BannerAdminService(
    MarketDbContext db, ImageProcessor imageProcessor, ICatalogCacheInvalidator cacheInvalidator,
    IOptions<ImageProcessingOptions> options, IAuditLog auditLog)
    : IBannerAdminService
{
    public async Task<IReadOnlyList<BannerAdminItem>> ListAsync(CancellationToken cancellationToken)
    {
        var banners = await db.Banners.AsNoTracking().OrderBy(b => b.Order).ToListAsync(cancellationToken);
        return banners.Select(ToItem).ToList();
    }

    public async Task<BannerAdminItem?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var banner = await db.Banners.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        return banner is null ? null : ToItem(banner);
    }

    public async Task<BannerOperationResult> CreateAsync(
        BannerInput input, byte[] imageContent, string imageFileName, string imagesRoot, string actingUserId,
        string actingUserName, CancellationToken cancellationToken)
    {
        var validationError = ValidateLink(input.LinkUrl, input.IsExternal);
        if (validationError is not null)
        {
            return BannerOperationResult.Failure(validationError);
        }

        var sizeError = ValidateSize(imageContent);
        if (sizeError is not null)
        {
            return BannerOperationResult.Failure(sizeError);
        }

        var maxOrder = await db.Banners.AsNoTracking().Select(b => (int?)b.Order).MaxAsync(cancellationToken);
        var order = (maxOrder ?? -1) + 1;

        Banner banner;
        try
        {
            banner = new Banner(
                input.Title, input.Subtitle, string.Empty, input.Alt, input.LinkUrl, input.IsExternal,
                input.ShowFromUtc, input.ShowToUtc, order);
        }
        catch (ArgumentException ex)
        {
            return BannerOperationResult.Failure(ex.Message);
        }

        var processed = imageProcessor.ProcessBannerImage(imageContent, imagesRoot, NextBaseName());
        if (processed is null)
        {
            return BannerOperationResult.Failure($"Файл «{imageFileName}» не распознан как изображение.");
        }

        banner.SetImage(processed);

        db.Banners.Add(banner);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "BannerCreate", "Banner", banner.Id.ToString(), $"Баннер «{banner.Title}» создан"),
            cancellationToken);
        return BannerOperationResult.CreatedResult(banner.Id);
    }

    public async Task<BannerOperationResult> UpdateAsync(
        int id, BannerInput input, byte[]? imageContent, string imageFileName, string imagesRoot,
        string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var banner = await db.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null)
        {
            return BannerOperationResult.Failure("Баннер не найден.");
        }

        var validationError = ValidateLink(input.LinkUrl, input.IsExternal);
        if (validationError is not null)
        {
            return BannerOperationResult.Failure(validationError);
        }

        if (imageContent is not null)
        {
            var sizeError = ValidateSize(imageContent);
            if (sizeError is not null)
            {
                return BannerOperationResult.Failure(sizeError);
            }

            var oldImagePath = banner.ImagePath;
            var processed = imageProcessor.ProcessBannerImage(imageContent, imagesRoot, NextBaseName());
            if (processed is null)
            {
                return BannerOperationResult.Failure($"Файл «{imageFileName}» не распознан как изображение.");
            }

            banner.SetImage(processed);
            imageProcessor.DeleteFile(imagesRoot, oldImagePath);
        }

        try
        {
            banner.UpdateDetails(
                input.Title, input.Subtitle, input.Alt, input.LinkUrl, input.IsExternal,
                input.ShowFromUtc, input.ShowToUtc);
        }
        catch (ArgumentException ex)
        {
            return BannerOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "BannerUpdate", "Banner", banner.Id.ToString(), $"Баннер «{banner.Title}» изменён"),
            cancellationToken);
        return BannerOperationResult.Success();
    }

    public Task<BannerOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetVisibleAsync(id, visible: true, actingUserId, actingUserName, cancellationToken);

    public Task<BannerOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetVisibleAsync(id, visible: false, actingUserId, actingUserName, cancellationToken);

    private async Task<BannerOperationResult> SetVisibleAsync(
        int id, bool visible, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var banner = await db.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null)
        {
            return BannerOperationResult.Failure("Баннер не найден.");
        }

        if (visible)
        {
            banner.Activate();
        }
        else
        {
            banner.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, visible ? "BannerActivate" : "BannerDeactivate", "Banner", id.ToString(),
                $"Баннер «{banner.Title}» {(visible ? "включён" : "выключен")}"),
            cancellationToken);
        return BannerOperationResult.Success();
    }

    public Task<BannerOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: -1, cancellationToken);

    public Task<BannerOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: 1, cancellationToken);

    private async Task<BannerOperationResult> SwapWithSiblingAsync(int id, int direction, CancellationToken cancellationToken)
    {
        var banners = await db.Banners.OrderBy(b => b.Order).ThenBy(b => b.Id).ToListAsync(cancellationToken);
        var index = banners.FindIndex(b => b.Id == id);
        if (index < 0)
        {
            return BannerOperationResult.Failure("Баннер не найден.");
        }

        var swapWithIndex = index + direction;
        if (swapWithIndex < 0 || swapWithIndex >= banners.Count)
        {
            return BannerOperationResult.Failure("Баннер уже на краю списка.");
        }

        var current = banners[index];
        var swapWith = banners[swapWithIndex];
        var currentOrder = current.Order;
        current.SetOrder(swapWith.Order);
        swapWith.SetOrder(currentOrder);

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateHomeAsync(cancellationToken);
        return BannerOperationResult.Success();
    }

    private string? ValidateSize(byte[] imageContent)
    {
        var maxBytes = options.Value.MaxUploadBytes;
        if (imageContent.LongLength > maxBytes)
        {
            return $"Файл больше {maxBytes / (1024 * 1024)} МБ.";
        }

        return null;
    }

    // Внутренняя ссылка собирается консолью из выбора категории/продавца/страницы (готовые
    // пути) — свободный ввод пути форма не предлагает. Прямой POST в обход формы всё равно
    // отклонён этой же проверкой.
    private static string? ValidateLink(string linkUrl, bool isExternal)
    {
        if (string.IsNullOrEmpty(linkUrl))
        {
            return null;
        }

        if (isExternal)
        {
            return linkUrl.StartsWith("http://", StringComparison.Ordinal) || linkUrl.StartsWith("https://", StringComparison.Ordinal)
                ? null
                : "Внешняя ссылка должна начинаться с http:// или https://.";
        }

        return linkUrl.StartsWith("/category/", StringComparison.Ordinal)
            || linkUrl.StartsWith("/seller/", StringComparison.Ordinal)
            || linkUrl.StartsWith("/page/", StringComparison.Ordinal)
            ? null
            : "Внутренняя ссылка должна вести на категорию, продавца или страницу.";
    }

    private static string NextBaseName() => Guid.NewGuid().ToString("N");

    private static BannerAdminItem ToItem(Banner b) => new(
        b.Id, b.Title, b.Subtitle, b.ImagePath, b.Alt, b.LinkUrl, b.IsExternal, b.ShowFromUtc, b.ShowToUtc,
        b.IsVisible, b.Order);
}
