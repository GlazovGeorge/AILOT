using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Persistence;

public class SellerProfileServiceConcurrencyTests : InfrastructureTestBase
{
    [Fact]
    public async Task UpdateAsync_RowChangedSinceRead_ReturnsConflictAndKeepsWinnerValues()
    {
        var userId = "user-" + Guid.NewGuid();

        await using (var setup = TestDbContextFactory.Create())
        {
            // Register заводит заявку с учётной записью сразу (Pending); Approve переводит
            // её в Active — тот же путь, что обычная саморегистрация продавца, без обхода домена.
            var seller = Seller.Register(
                Slug.Create("conflict-" + Guid.NewGuid().ToString("N")), "Исходное имя",
                "Исходное описание", userId);
            seller.Approve();
            setup.Sellers.Add(seller);
            await setup.SaveChangesAsync(CancellationToken.None);
        }

        // Обе «вкладки» открывают форму одновременно — читают один и тот же токен xmin.
        await using var tabA = TestDbContextFactory.Create();
        await using var tabB = TestDbContextFactory.Create();
        var imageProcessor = new ImageProcessor(Options.Create(new ImageProcessingOptions()));
        var serviceA = new SellerProfileService(tabA, new NoOpCacheInvalidator(), new NoOpAuditLog(), imageProcessor);
        var serviceB = new SellerProfileService(tabB, new NoOpCacheInvalidator(), new NoOpAuditLog(), imageProcessor);

        var profileA = await serviceA.GetAsync(userId, CancellationToken.None);
        var profileB = await serviceB.GetAsync(userId, CancellationToken.None);
        Assert.NotNull(profileA);
        Assert.NotNull(profileB);
        Assert.Equal(profileA!.RowVersion, profileB!.RowVersion);

        // Вкладка A сохраняет первой — обычное успешное обновление.
        var resultA = await serviceA.UpdateAsync(
            userId, new SellerProfileInput("Имя от A", "Описание A", "Наличные", "Курьером"),
            profileA.RowVersion, CancellationToken.None);
        Assert.Equal(SellerProfileOutcome.Success, resultA.Outcome);

        // Вкладка B сохраняет вторым тем же (уже устаревшим) токеном — конфликт, а не тихая
        // перезапись и не 500.
        var resultB = await serviceB.UpdateAsync(
            userId, new SellerProfileInput("Имя от B", "Описание B", "Наличные", "Курьером"),
            profileB.RowVersion, CancellationToken.None);
        Assert.Equal(SellerProfileOutcome.Conflict, resultB.Outcome);
        Assert.NotEmpty(resultB.Errors);

        await using var verify = TestDbContextFactory.Create();
        var persisted = await verify.Sellers.AsNoTracking().FirstAsync(s => s.UserId == userId, CancellationToken.None);
        Assert.Equal("Имя от A", persisted.Name);

        // Повторное сохранение из вкладки B с обновлённым токеном проходит — конфликт не блокирует
        // работу навсегда, только требует свежего чтения.
        var refreshed = await serviceB.GetAsync(userId, CancellationToken.None);
        Assert.NotNull(refreshed);
        var resultRetry = await serviceB.UpdateAsync(
            userId, new SellerProfileInput("Имя от B", "Описание B", "Наличные", "Курьером"),
            refreshed!.RowVersion, CancellationToken.None);
        Assert.Equal(SellerProfileOutcome.Success, resultRetry.Outcome);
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
