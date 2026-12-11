using Market.Application;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Identity;

/// <inheritdoc cref="ISellerProfileService"/>
internal sealed class SellerProfileService(
    MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog, ImageProcessor imageProcessor)
    : ISellerProfileService
{
    public async Task<SellerProfile?> GetAsync(string sellerUserId, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => new SellerProfile(
                s.Slug.Value, s.Name, s.Description, s.PaymentTerms, s.DeliveryTerms, EF.Property<uint>(s, "xmin"), s.LogoPath))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<SellerProfileOperationResult> UpdateAsync(
        string sellerUserId, SellerProfileInput input, uint rowVersion, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return SellerProfileOperationResult.NotFound();
        }

        // Значение xmin, снятое при открытии формы, становится «ожидаемым исходным» —
        // SaveChanges допишет его в WHERE и провалится, если строку успели изменить.
        db.Entry(seller).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            seller.UpdateProfile(input.Name, input.Description, input.PaymentTerms, input.DeliveryTerms);
        }
        catch (ArgumentException ex)
        {
            return SellerProfileOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(seller).State = EntityState.Detached;
            return SellerProfileOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateSellerProfileAsync(seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, seller.Name, "SellerProfileUpdate", "Seller", seller.Id.ToString(), $"Продавец «{seller.Name}»: профиль изменён"),
            cancellationToken);
        return SellerProfileOperationResult.Success();
    }

    public async Task<SellerProfileOperationResult> UploadLogoAsync(
        string sellerUserId, byte[] content, string imagesRoot, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return SellerProfileOperationResult.NotFound();
        }

        var processed = imageProcessor.ProcessSellerLogoImage(content, imagesRoot, seller.Slug.Value);
        if (processed is null)
        {
            return SellerProfileOperationResult.Failure("Файл не распознан как изображение.");
        }

        seller.SetLogo(processed);
        await db.SaveChangesAsync(cancellationToken);

        await cacheInvalidator.InvalidateSellerProfileAsync(seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, seller.Name, "SellerLogoUpload", "Seller", seller.Id.ToString(), $"Продавец «{seller.Name}»: логотип загружен"),
            cancellationToken);
        return SellerProfileOperationResult.Success();
    }

    public async Task<SellerProfileOperationResult> RemoveLogoAsync(
        string sellerUserId, string imagesRoot, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return SellerProfileOperationResult.NotFound();
        }

        var oldLogoPath = seller.LogoPath;
        seller.RemoveLogo();
        await db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(oldLogoPath))
        {
            imageProcessor.DeleteFile(imagesRoot, oldLogoPath);
        }

        await cacheInvalidator.InvalidateSellerProfileAsync(seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, seller.Name, "SellerLogoRemove", "Seller", seller.Id.ToString(), $"Продавец «{seller.Name}»: логотип удалён"),
            cancellationToken);
        return SellerProfileOperationResult.Success();
    }
}
