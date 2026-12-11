using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Identity;

/// <inheritdoc cref="ISellerAdminService"/>
internal sealed class SellerAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : ISellerAdminService
{
    public async Task<IReadOnlyList<SellerApplicationItem>> ListPendingAsync(CancellationToken cancellationToken) =>
        await (
            from seller in db.Sellers.AsNoTracking()
            join user in db.Users.AsNoTracking() on seller.UserId equals user.Id
            where seller.State == SellerState.Pending && user.EmailConfirmed
            orderby seller.CreatedAtUtc
            select new SellerApplicationItem(seller.Id, seller.Name, user.Email!, seller.Description, seller.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SellerApplicationItem>> ListApprovedAsync(CancellationToken cancellationToken) =>
        await (
            from seller in db.Sellers.AsNoTracking()
            where seller.State == SellerState.Active
            orderby seller.Name
            select new SellerApplicationItem(
                seller.Id, seller.Name,
                db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
                seller.Description, seller.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

    public Task<SellerDecisionResult> ApproveAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Approve(), cancellationToken,
            auditAction: "seller.approve", actingUserId, actingUserName);

    public Task<SellerDecisionResult> RejectAsync(
        int sellerId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Reject(), cancellationToken,
            auditAction: "seller.reject", actingUserId, actingUserName);

    public async Task<IReadOnlyList<SellerConsoleItem>> ListAllAsync(CancellationToken cancellationToken)
    {
        var sellers = await (
            from seller in db.Sellers.AsNoTracking()
            select new
            {
                seller.Id, seller.Name, seller.State, seller.CreatedAtUtc,
                Email = db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
            })
            .ToListAsync(cancellationToken);

        var productCounts = await db.Products.AsNoTracking()
            .GroupBy(p => p.SellerId)
            .Select(g => new { SellerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SellerId, x => x.Count, cancellationToken);
        var orderCounts = await db.Orders.AsNoTracking()
            .GroupBy(o => o.SellerId)
            .Select(g => new { SellerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SellerId, x => x.Count, cancellationToken);

        return sellers
            .Select(s => new SellerConsoleItem(
                s.Id, s.Name, s.Email, s.State,
                productCounts.GetValueOrDefault(s.Id), orderCounts.GetValueOrDefault(s.Id), s.CreatedAtUtc))
            .ToList();
    }

    public async Task<SellerConsoleDetails?> GetDetailsAsync(int sellerId, CancellationToken cancellationToken)
    {
        var found = await (
            from seller in db.Sellers.AsNoTracking()
            where seller.Id == sellerId
            select new
            {
                seller.Id, seller.Slug, seller.Name, seller.Description, seller.PaymentTerms, seller.DeliveryTerms,
                seller.State, seller.CreatedAtUtc,
                Email = db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email!).FirstOrDefault() ?? string.Empty,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var productCount = await db.Products.AsNoTracking().CountAsync(p => p.SellerId == sellerId, cancellationToken);
        var orderCount = await db.Orders.AsNoTracking().CountAsync(o => o.SellerId == sellerId, cancellationToken);
        return new SellerConsoleDetails(
            found.Id, found.Slug.Value, found.Name, found.Email, found.Description, found.PaymentTerms, found.DeliveryTerms,
            found.State, productCount, orderCount, found.CreatedAtUtc);
    }

    public Task<SellerDecisionResult> BlockAsync(
        int sellerId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Task.FromResult(SellerDecisionResult.Failure("Причина блокировки обязательна."));
        }

        return DecideAsync(
            sellerId, seller => seller.Block(), cancellationToken,
            auditAction: "seller.block", actingUserId, actingUserName, reason);
    }

    public Task<SellerDecisionResult> UnblockAsync(
        int sellerId, string? reason, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        DecideAsync(
            sellerId, seller => seller.Unblock(), cancellationToken,
            auditAction: "seller.unblock", actingUserId, actingUserName, reason);

    private async Task<SellerDecisionResult> DecideAsync(
        int sellerId, Action<Seller> transition, CancellationToken cancellationToken,
        string? auditAction = null, string? actingUserId = null, string? actingUserName = null, string? reason = null)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.Id == sellerId, cancellationToken);
        if (seller is null)
        {
            return SellerDecisionResult.Failure("Заявка не найдена.");
        }

        try
        {
            transition(seller);
        }
        catch (InvalidOperationException ex)
        {
            return SellerDecisionResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Действие без токена формы (одобрить/отклонить/блокировать/разблокировать) — соседняя
            // сессия успела изменить или удалить ту же строку продавца между открытием списка
            // и решением; список консоли перечитывается заново вызывающей страницей.
            db.Entry(seller).State = EntityState.Detached;
            return SellerDecisionResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        // Пустой продавец (только что отклонённая заявка) даёт пустые списки — вызов безвреден,
        // тот же путь для одобрения, отклонения, блокировки и разблокировки проще, чем разводить
        // их по разным сбросам кэша.
        var productSlugs = await db.Products.AsNoTracking()
            .Where(p => p.SellerId == seller.Id).Select(p => p.Slug.Value).ToListAsync(cancellationToken);
        var categorySlugs = await db.Products.AsNoTracking()
            .Where(p => p.SellerId == seller.Id).Select(p => p.Category.Slug.Value).Distinct()
            .ToListAsync(cancellationToken);
        await cacheInvalidator.InvalidateSellerStateAsync(
            seller.Slug.Value, productSlugs, categorySlugs, cancellationToken);

        if (auditAction is not null)
        {
            var description = string.IsNullOrWhiteSpace(reason)
                ? $"Продавец «{seller.Name}»"
                : $"Продавец «{seller.Name}» — причина: {reason}";
            await auditLog.WriteAsync(
                new AuditRecord(actingUserId, actingUserName!, auditAction, "Seller", seller.Id.ToString(), description),
                cancellationToken);
        }

        var notifyEmail = seller.UserId is null
            ? null
            : await db.Users.Where(u => u.Id == seller.UserId).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken);
        return SellerDecisionResult.Success(notifyEmail);
    }
}
