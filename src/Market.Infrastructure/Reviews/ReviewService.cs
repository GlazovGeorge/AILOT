using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Reviews;

/// <inheritdoc cref="IReviewService"/>
internal sealed class ReviewService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog) : IReviewService
{
    public async Task<IReadOnlyList<ReviewItem>> GetPublishedForProductAsync(
        int productId, CancellationToken cancellationToken) =>
        await db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Published)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReviewItem(r.AuthorName, r.Text, r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken cancellationToken)
    {
        var customerId = await db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return customerId is not null
            && await db.Reviews.AnyAsync(r => r.ProductId == productId && r.CustomerId == customerId, cancellationToken);
    }

    public async Task<ReviewSubmissionResult> SubmitAsync(
        string userId, int productId, string text, CancellationToken cancellationToken)
    {
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (customer is null)
        {
            return ReviewSubmissionResult.Failure(
                ReviewSubmissionOutcome.NotACustomer, "Клиентская запись не найдена.");
        }

        var alreadyReviewed = await db.Reviews
            .AnyAsync(r => r.ProductId == productId && r.CustomerId == customer.Id, cancellationToken);
        if (alreadyReviewed)
        {
            return ReviewSubmissionResult.Failure(
                ReviewSubmissionOutcome.AlreadyReviewed, "Вы уже оставляли отзыв на этот товар.");
        }

        Review review;
        try
        {
            review = new Review(productId, customer.Id, customer.Name, text);
        }
        catch (ArgumentException ex)
        {
            return ReviewSubmissionResult.Failure(ReviewSubmissionOutcome.InvalidText, ex.Message);
        }

        db.Reviews.Add(review);
        await db.SaveChangesAsync(cancellationToken);

        return ReviewSubmissionResult.Success();
    }

    public async Task<Paged<ReviewConsoleItem>> ListForConsoleAsync(
        ReviewStatus? status, int page, CancellationToken cancellationToken)
    {
        var query = db.Reviews.AsNoTracking()
            .Where(r => status == null || r.Status == status)
            .OrderByDescending(r => r.CreatedAtUtc);

        return await ToPagedItemsAsync(query, page, cancellationToken);
    }

    public async Task<bool> PublishAsync(
        int reviewId, string moderatorUserId, string moderatorUserName, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null)
        {
            return false;
        }

        review.Publish(moderatorUserName);
        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(review.ProductId, cancellationToken);
        // Без текста отзыва в записи — только идентификатор, как удаление клиента в консоли.
        await auditLog.WriteAsync(
            new AuditRecord(moderatorUserId, moderatorUserName, "ReviewPublish", "Review", reviewId.ToString(), $"Отзыв #{reviewId} опубликован"),
            cancellationToken);
        return true;
    }

    public async Task<bool> HideAsync(
        int reviewId, string moderatorUserId, string moderatorUserName, CancellationToken cancellationToken)
    {
        var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null)
        {
            return false;
        }

        review.Hide(moderatorUserName);
        await db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(review.ProductId, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(moderatorUserId, moderatorUserName, "ReviewHide", "Review", reviewId.ToString(), $"Отзыв #{reviewId} скрыт"),
            cancellationToken);
        return true;
    }

    // Отзыв виден только на странице своего товара (тег product:<slug>) — переиспользуем тот же
    // сброс, что правка карточки, категория/продавец товара публикацию отзыва не меняют.
    private async Task InvalidateProductCacheAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return;
        }

        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
    }

    public async Task<Paged<ReviewConsoleItem>> ListForSellerAsync(
        string sellerUserId, int page, CancellationToken cancellationToken)
    {
        var sellerId = await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (sellerId is null)
        {
            return new Paged<ReviewConsoleItem>([], 1, 1);
        }

        var query = db.Reviews.AsNoTracking()
            .Where(r => db.Products.Any(p => p.Id == r.ProductId && p.SellerId == sellerId))
            .OrderByDescending(r => r.CreatedAtUtc);

        return await ToPagedItemsAsync(query, page, cancellationToken);
    }

    public async Task AnonymizeForCustomerAsync(int customerId, CancellationToken cancellationToken)
    {
        var reviews = await db.Reviews.Where(r => r.CustomerId == customerId).ToListAsync(cancellationToken);
        foreach (var review in reviews)
        {
            review.Anonymize();
        }

        if (reviews.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<Paged<ReviewConsoleItem>> ToPagedItemsAsync(
        IOrderedQueryable<Review> query, int page, CancellationToken cancellationToken)
    {
        var paged = await Paging.ToPagedAsync(query, page, cancellationToken);
        var productIds = paged.Items.Select(r => r.ProductId).Distinct().ToList();
        var productNames = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var items = paged.Items
            .Select(r => new ReviewConsoleItem(
                r.Id, r.ProductId, productNames.GetValueOrDefault(r.ProductId, "Товар удалён"), r.AuthorName,
                r.Text, r.Status, r.CreatedAtUtc, r.ModeratedAtUtc, r.ModeratedByUserName))
            .ToList();

        return new Paged<ReviewConsoleItem>(items, paged.Page, paged.TotalPages);
    }
}
