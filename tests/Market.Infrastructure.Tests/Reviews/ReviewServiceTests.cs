using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Reviews;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Reviews;

public class ReviewServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task SubmitAsync_FirstReviewFromLinkedBuyer_Succeeds()
    {
        var (userId, _, productId, _) = await SeedBuyerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.SubmitAsync(userId, productId, "Хороший товар", CancellationToken.None);

        Assert.Equal(ReviewSubmissionOutcome.Success, result.Outcome);
    }

    [Fact]
    public async Task SubmitAsync_SecondReviewSameCustomerSameProduct_ReturnsAlreadyReviewed()
    {
        var (userId, _, productId, _) = await SeedBuyerAndProductAsync();

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.SubmitAsync(userId, productId, "Первый отзыв", CancellationToken.None);
        }

        await using var second = TestDbContextFactory.Create();
        var secondService = new ReviewService(second, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var result = await secondService.SubmitAsync(userId, productId, "Второй отзыв", CancellationToken.None);

        Assert.Equal(ReviewSubmissionOutcome.AlreadyReviewed, result.Outcome);

        await using var verify = TestDbContextFactory.Create();
        var count = await verify.Reviews.CountAsync(r => r.ProductId == productId, CancellationToken.None);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task SubmitAsync_UserWithoutCustomerRecord_ReturnsNotACustomer()
    {
        var (_, _, productId, _) = await SeedBuyerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.SubmitAsync("no-such-user", productId, "Текст", CancellationToken.None);

        Assert.Equal(ReviewSubmissionOutcome.NotACustomer, result.Outcome);
    }

    [Fact]
    public async Task SubmitAsync_EmptyText_ReturnsInvalidTextAndDoesNotCreateRow()
    {
        var (userId, _, productId, _) = await SeedBuyerAndProductAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.SubmitAsync(userId, productId, "   ", CancellationToken.None);

        Assert.Equal(ReviewSubmissionOutcome.InvalidText, result.Outcome);

        await using var verify = TestDbContextFactory.Create();
        Assert.Equal(0, await verify.Reviews.CountAsync(r => r.ProductId == productId, CancellationToken.None));
    }

    [Fact]
    public async Task GetPublishedForProductAsync_OnlyReturnsPublishedNotPendingOrHidden()
    {
        var (userId, _, productId, _) = await SeedBuyerAndProductAsync();

        int reviewId;
        await using (var db = TestDbContextFactory.Create())
        {
            var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.SubmitAsync(userId, productId, "Ожидает публикации", CancellationToken.None);
            reviewId = await db.Reviews.Where(r => r.ProductId == productId).Select(r => r.Id).SingleAsync(CancellationToken.None);
        }

        await using var readBefore = TestDbContextFactory.Create();
        var beforePublish = await new ReviewService(readBefore, new NoOpCacheInvalidator(), new NoOpAuditLog())
            .GetPublishedForProductAsync(productId, CancellationToken.None);
        Assert.Empty(beforePublish);

        await using (var publishDb = TestDbContextFactory.Create())
        {
            var service = new ReviewService(publishDb, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.PublishAsync(reviewId, "owner-1", "Владелец", CancellationToken.None);
        }

        await using var readAfter = TestDbContextFactory.Create();
        var afterPublish = await new ReviewService(readAfter, new NoOpCacheInvalidator(), new NoOpAuditLog())
            .GetPublishedForProductAsync(productId, CancellationToken.None);
        Assert.Single(afterPublish);

        await using (var hideDb = TestDbContextFactory.Create())
        {
            var service = new ReviewService(hideDb, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.HideAsync(reviewId, "owner-1", "Владелец", CancellationToken.None);
        }

        await using var readAfterHide = TestDbContextFactory.Create();
        var afterHide = await new ReviewService(readAfterHide, new NoOpCacheInvalidator(), new NoOpAuditLog())
            .GetPublishedForProductAsync(productId, CancellationToken.None);
        Assert.Empty(afterHide);
    }

    [Fact]
    public async Task PublishAsync_UnknownId_ReturnsFalse()
    {
        await using var db = TestDbContextFactory.Create();
        var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        Assert.False(await service.PublishAsync(-1, "owner-1", "Владелец", CancellationToken.None));
    }

    [Fact]
    public async Task ListForSellerAsync_ReturnsOnlyReviewsOfOwnProducts()
    {
        var (buyerUserId, _, productId, sellerUserId) = await SeedBuyerAndProductAsync();

        await using var otherSetup = TestDbContextFactory.Create();
        var otherCategory = new Category(Slug.Create("cat-other-" + Guid.NewGuid().ToString("N")), "Другая категория", 0);
        var otherSeller = new Seller(
            Slug.Create("review-other-seller-" + Guid.NewGuid().ToString("N")), "Другой продавец", "Описание",
            "Наличные", "Курьером");
        var otherProduct = new Product(
            Slug.Create("review-other-product-" + Guid.NewGuid().ToString("N")), otherSeller, otherCategory,
            "Чужой товар", "SKU-OTHER", "Кратко", "<p>Полно</p>", 5000, 3);
        otherSetup.Categories.Add(otherCategory);
        otherSetup.Sellers.Add(otherSeller);
        otherSetup.Products.Add(otherProduct);
        await otherSetup.SaveChangesAsync(CancellationToken.None);

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.SubmitAsync(buyerUserId, productId, "Отзыв на товар продавца", CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var otherCustomer = new Customer("Другой покупатель", "other-" + Guid.NewGuid().ToString("N") + "@example.test", null, string.Empty);
            db.Customers.Add(otherCustomer);
            await db.SaveChangesAsync(CancellationToken.None);
            db.Reviews.Add(new Review(otherProduct.Id, otherCustomer.Id, otherCustomer.Name, "Отзыв на чужой товар"));
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var readDb = TestDbContextFactory.Create();
        var readService = new ReviewService(readDb, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var page = await readService.ListForSellerAsync(sellerUserId, 1, CancellationToken.None);

        Assert.Single(page.Items);
        Assert.Equal(productId, page.Items[0].ProductId);
    }

    [Fact]
    public async Task AnonymizeForCustomerAsync_ReplacesAuthorNameOnAllReviewsOfThatCustomer()
    {
        var (userId, customerId, productId, _) = await SeedBuyerAndProductAsync();

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.SubmitAsync(userId, productId, "Текст перед удалением", CancellationToken.None);
        }

        await using (var db = TestDbContextFactory.Create())
        {
            var service = new ReviewService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.AnonymizeForCustomerAsync(customerId, CancellationToken.None);
        }

        await using var verify = TestDbContextFactory.Create();
        var review = await verify.Reviews.AsNoTracking().SingleAsync(r => r.ProductId == productId, CancellationToken.None);
        Assert.Equal("Покупатель", review.AuthorName);
        Assert.Null(review.CustomerId);
        Assert.Equal("Текст перед удалением", review.Text);
    }

    private static async Task<(string UserId, int CustomerId, int ProductId, string SellerUserId)> SeedBuyerAndProductAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var category = new Category(Slug.Create("cat-review-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var sellerUserId = "seller-" + Guid.NewGuid().ToString("N");
        var seller = Seller.Register(
            Slug.Create("review-seller-" + Guid.NewGuid().ToString("N")), "Продавец отзывов", "Описание", sellerUserId);
        var product = new Product(
            Slug.Create("review-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар с отзывами",
            "SKU-REVIEW", "Кратко", "<p>Полно</p>", 10000, 3);

        var userId = "buyer-" + Guid.NewGuid().ToString("N");
        var customer = new Customer("Покупатель Тест", "buyer-" + Guid.NewGuid().ToString("N") + "@example.test", null, string.Empty);
        customer.LinkUser(userId);

        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.Add(product);
        setup.Customers.Add(customer);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (userId, customer.Id, product.Id, sellerUserId);
    }

    private sealed class NoOpCacheInvalidator : ICatalogCacheInvalidator
    {
        public Task InvalidateProductAsync(
            string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerStateAsync(
            string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateSiteAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidatePageAsync(string pageSlug, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task InvalidateHomeAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
