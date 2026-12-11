using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IPromoCodeAdminService"/>
internal sealed class PromoCodeService(MarketDbContext db, IAuditLog auditLog) : IPromoCodeAdminService, IPromoCodeQueries
{
    public async Task<IReadOnlyList<PromoCodeAdminItem>> ListAsync(string sellerUserId, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return [];
        }

        return await db.PromoCodes.AsNoTracking()
            .Where(c => c.SellerId == sellerId)
            .OrderByDescending(c => c.FromUtc)
            .Select(c => ToItem(c))
            .ToListAsync(cancellationToken);
    }

    public async Task<PromoCodeAdminItem?> GetAsync(string sellerUserId, int id, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        var code = await db.PromoCodes.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id && c.SellerId == sellerId, cancellationToken);
        return code is null ? null : ToItem(code);
    }

    public async Task<PromoCodeOperationResult> CreateAsync(
        string sellerUserId, PromoCodeInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return PromoCodeOperationResult.Failure("Профиль продавца не найден.");
        }

        PromoCode code;
        try
        {
            code = new PromoCode(
                sellerId.Value, input.Code ?? string.Empty, input.FromUtc, input.ToUtc, input.DiscountType, input.Value,
                input.MaxUses, input.Comment ?? string.Empty);
        }
        catch (ArgumentException ex)
        {
            return PromoCodeOperationResult.Failure(ex.Message);
        }

        if (await db.PromoCodes.AsNoTracking().AnyAsync(c => c.SellerId == sellerId && c.Code == code.Code, cancellationToken))
        {
            return PromoCodeOperationResult.Failure($"Код «{code.Code}» у вас уже есть.");
        }

        db.PromoCodes.Add(code);
        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "PromoCodeCreate", "PromoCode", code.Id.ToString(), $"Промокод «{code.Code}» создан"),
            cancellationToken);
        return PromoCodeOperationResult.CreatedResult(code.Id);
    }

    public async Task<PromoCodeOperationResult> UpdateAsync(
        string sellerUserId, int id, PromoCodeInput input, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var (code, notFound) = await LoadOwnAsync(sellerUserId, id, cancellationToken);
        if (notFound)
        {
            return PromoCodeOperationResult.NotFound();
        }

        try
        {
            code!.UpdateDetails(input.FromUtc, input.ToUtc, input.DiscountType, input.Value, input.MaxUses, input.Comment ?? string.Empty);
        }
        catch (ArgumentException ex)
        {
            return PromoCodeOperationResult.Failure(ex.Message);
        }

        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "PromoCodeUpdate", "PromoCode", id.ToString(), $"Промокод «{code.Code}» изменён"),
            cancellationToken);
        return PromoCodeOperationResult.Success();
    }

    public Task<PromoCodeOperationResult> ActivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(sellerUserId, id, active: true, actingUserId, actingUserName, cancellationToken);

    public Task<PromoCodeOperationResult> DeactivateAsync(
        string sellerUserId, int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(sellerUserId, id, active: false, actingUserId, actingUserName, cancellationToken);

    public async Task<IReadOnlyList<PromoCode>> FindApplicableAsync(string code, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var normalized = PromoCode.Normalize(code);
        if (normalized.Length == 0)
        {
            return [];
        }

        var candidates = await db.PromoCodes.AsNoTracking()
            .Where(c => c.Code == normalized && c.IsActive)
            .ToListAsync(cancellationToken);
        return candidates.Where(c => c.IsApplicableAt(nowUtc)).ToList();
    }

    private async Task<PromoCodeOperationResult> SetActiveAsync(
        string sellerUserId, int id, bool active, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var (code, notFound) = await LoadOwnAsync(sellerUserId, id, cancellationToken);
        if (notFound)
        {
            return PromoCodeOperationResult.NotFound();
        }

        if (active)
        {
            code!.Activate();
        }
        else
        {
            code!.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, active ? "PromoCodeActivate" : "PromoCodeDeactivate", "PromoCode",
                id.ToString(), $"Промокод «{code.Code}» {(active ? "включён" : "выключен")}"),
            cancellationToken);
        return PromoCodeOperationResult.Success();
    }

    private async Task<(PromoCode? Code, bool NotFound)> LoadOwnAsync(string sellerUserId, int id, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return (null, true);
        }

        var code = await db.PromoCodes.FirstOrDefaultAsync(c => c.Id == id && c.SellerId == sellerId, cancellationToken);
        return (code, code is null);
    }

    private async Task<int?> ResolveSellerIdAsync(string sellerUserId, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static PromoCodeAdminItem ToItem(PromoCode c) =>
        new(c.Id, c.Code, c.FromUtc, c.ToUtc, c.DiscountType, c.Value, c.MaxUses, c.Uses, c.IsActive, c.Comment);
}
