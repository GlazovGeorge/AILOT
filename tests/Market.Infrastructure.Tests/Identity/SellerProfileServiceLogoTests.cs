using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Tests.Identity;

public class SellerProfileServiceLogoTests : InfrastructureTestBase
{
    // 1x1 прозрачный PNG — тот же приём, что BannerAdminServiceTests.
    private static readonly byte[] TestImageBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private readonly string _imagesRoot =
        Path.Combine(Path.GetTempPath(), "market2-seller-logo-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task UploadLogoAsync_ValidImage_SavesPathAndFile()
    {
        var userId = "user-" + Guid.NewGuid();
        await SeedSellerAsync(userId, "upload-" + Guid.NewGuid().ToString("N"));

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadLogoAsync(userId, TestImageBytes, _imagesRoot, CancellationToken.None);

        Assert.Equal(SellerProfileOutcome.Success, result.Outcome);
        var profile = await service.GetAsync(userId, CancellationToken.None);
        Assert.NotNull(profile!.LogoPath);
        Assert.True(File.Exists(Path.Combine(_imagesRoot, profile.LogoPath!.Replace('/', Path.DirectorySeparatorChar))));
    }

    [Fact]
    public async Task RemoveLogoAsync_ExistingLogo_DeletesFileAndClearsPath()
    {
        var userId = "user-" + Guid.NewGuid();
        await SeedSellerAsync(userId, "remove-" + Guid.NewGuid().ToString("N"));

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);
        await service.UploadLogoAsync(userId, TestImageBytes, _imagesRoot, CancellationToken.None);
        var uploaded = await service.GetAsync(userId, CancellationToken.None);
        var filePath = Path.Combine(_imagesRoot, uploaded!.LogoPath!.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(filePath));

        var result = await service.RemoveLogoAsync(userId, _imagesRoot, CancellationToken.None);

        Assert.Equal(SellerProfileOutcome.Success, result.Outcome);
        var profile = await service.GetAsync(userId, CancellationToken.None);
        Assert.Null(profile!.LogoPath);
        Assert.False(File.Exists(filePath));
    }

    [Fact]
    public async Task UploadLogoAsync_UserWithoutSeller_ReturnsNotFound()
    {
        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadLogoAsync("no-such-user-" + Guid.NewGuid(), TestImageBytes, _imagesRoot, CancellationToken.None);

        Assert.Equal(SellerProfileOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task UploadLogoAsync_NotAnImage_ReturnsFailure()
    {
        var userId = "user-" + Guid.NewGuid();
        await SeedSellerAsync(userId, "bad-" + Guid.NewGuid().ToString("N"));

        await using var db = TestDbContextFactory.Create();
        var service = CreateService(db);

        var result = await service.UploadLogoAsync(userId, [1, 2, 3, 4], _imagesRoot, CancellationToken.None);

        Assert.Equal(SellerProfileOutcome.ValidationFailed, result.Outcome);
        Assert.NotEmpty(result.Errors);
    }

    private static async Task SeedSellerAsync(string userId, string slugSuffix)
    {
        await using var setup = TestDbContextFactory.Create();
        var seller = Seller.Register(Slug.Create("logo-" + slugSuffix), "Продавец логотипа", "Описание", userId);
        seller.Approve();
        setup.Sellers.Add(seller);
        await setup.SaveChangesAsync(CancellationToken.None);
    }

    private static SellerProfileService CreateService(MarketDbContext db) =>
        new(db, new NoOpCacheInvalidator(), new NoOpAuditLog(), new ImageProcessor(Options.Create(new ImageProcessingOptions())));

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
