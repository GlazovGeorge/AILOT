using Market.Application;
using Market.Domain;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Email;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Reviews;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace Market.Infrastructure.Tests.Reviews;

public class ProductQuestionServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task AskAsync_Guest_CreatesQuestionVisibleImmediately()
    {
        var (_, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.AskAsync(null, productId, "Гость", "guest@example.test", "Сколько весит?", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.Success, result.Outcome);
        var questions = await service.GetForProductAsync(productId, CancellationToken.None);
        var question = Assert.Single(questions);
        Assert.Equal("Гость", question.AuthorName);
        Assert.False(question.AnsweredAtUtc.HasValue);
    }

    [Fact]
    public async Task AskAsync_GuestWithoutEmail_ReturnsValidationFailed()
    {
        var (_, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.AskAsync(null, productId, "Гость", null, "Сколько весит?", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.ValidationFailed, result.Outcome);
    }

    [Fact]
    public async Task AskAsync_LoggedInCustomer_UsesAccountNameIgnoringGuestFields()
    {
        var (_, productId) = await SeedProductAsync();
        var buyerUserId = "buyer-" + Guid.NewGuid();
        await using (var setup = TestDbContextFactory.Create())
        {
            var customer = new Customer("Настоящее имя", "real@example.test", null, string.Empty);
            customer.LinkUser(buyerUserId);
            setup.Customers.Add(customer);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.AskAsync(buyerUserId, productId, "Поддельное имя", "fake@example.test", "Сколько весит?", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.Success, result.Outcome);
        var question = Assert.Single(await service.GetForProductAsync(productId, CancellationToken.None));
        Assert.Equal("Настоящее имя", question.AuthorName);
    }

    [Fact]
    public async Task AnswerAsync_OwnProduct_SetsAnswer()
    {
        var (userId, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.AskAsync(null, productId, "Гость", "guest@example.test", "Сколько весит?", CancellationToken.None);
        var questionId = (await service.GetForProductAsync(productId, CancellationToken.None)).Single().Id;

        var result = await service.AnswerAsync(userId, questionId, "500 грамм.", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.Success, result.Outcome);
        var question = Assert.Single(await service.GetForProductAsync(productId, CancellationToken.None));
        Assert.Equal("500 грамм.", question.Answer);
        Assert.True(question.AnsweredAtUtc.HasValue);
    }

    [Fact]
    public async Task AnswerAsync_ForeignProduct_ReturnsNotFound()
    {
        var (_, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.AskAsync(null, productId, "Гость", "guest@example.test", "Сколько весит?", CancellationToken.None);
        var questionId = (await service.GetForProductAsync(productId, CancellationToken.None)).Single().Id;

        var result = await service.AnswerAsync("someone-else-" + Guid.NewGuid(), questionId, "500 грамм.", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task DeleteAsync_ExistingQuestion_RemovesIt()
    {
        var (_, productId) = await SeedProductAsync();
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.AskAsync(null, productId, "Гость", "guest@example.test", "Сколько весит?", CancellationToken.None);
        var questionId = (await service.GetForProductAsync(productId, CancellationToken.None)).Single().Id;

        var result = await service.DeleteAsync(questionId, "owner-1", "Владелец", CancellationToken.None);

        Assert.Equal(ProductQuestionOutcome.Success, result.Outcome);
        Assert.Empty(await service.GetForProductAsync(productId, CancellationToken.None));
    }

    private static async Task<(string UserId, int ProductId)> SeedProductAsync()
    {
        var userId = "seller-" + Guid.NewGuid();
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N");
        var seller = Seller.Register(Slug.Create("q-seller-" + suffix), "Продавец вопросов", "Описание", userId);
        seller.Approve();
        var category = new Category(Slug.Create("q-cat-" + suffix), "Категория", 0);
        var product = new Product(
            Slug.Create("q-product-" + suffix), seller, category, "Товар с вопросами", "SKU", "Кратко", "<p>Полно</p>", 10000, 5);
        setup.Sellers.Add(seller);
        setup.Categories.Add(category);
        setup.Products.Add(product);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (userId, product.Id);
    }

    private static ProductQuestionService CreateService(MarketDbContext db) => new(
        db, new NoOpCacheInvalidator(), new LoggingEmailSender(NullLogger<LoggingEmailSender>.Instance),
        new NoOpAuditLog(), NullLogger<ProductQuestionService>.Instance);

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
