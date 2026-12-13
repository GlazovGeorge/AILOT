using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Persistence;
using Ailot.Infrastructure.Problems;
using Ailot.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Tests.Problems;

public class ProductRequirementTests : InfrastructureTestBase
{
    private static async Task<(AilotDbContext Db, Product Product)> SeedAsync()
    {
        var db = TestDbContextFactory.Create();
        var seller = new Seller(Slug.Create("executor-1"), "Исполнитель", "Описание", "постоплата", "2 дня");
        var category = new Category(Slug.Create("automation"), "Автоматизация", 1);
        var product = new Product(
            Slug.Create("crm-bot"), seller, category,
            "CRM-бот", "SKU-1", "Краткое описание", "<p>Описание</p>", 100_000, 1);
        db.AddRange(seller, category, product);
        await db.SaveChangesAsync();
        return (db, product);
    }

    private static ProductRequirementsService CreateService(AilotDbContext db) =>
        new(db, new FakeInvalidator());

    [Fact]
    public async Task SetRequirementsAsync_ReplacesRowsInOrder()
    {
        var (db, product) = await SeedAsync();
        var service = CreateService(db);

        await service.SetRequirementsAsync(
            product.Id,
            [
                new SolutionRequirementDraft(SolutionRequirementKind.Requirement, "Нужна CRM Битрикс24."),
                new SolutionRequirementDraft(SolutionRequirementKind.Recommendation, "Рекомендовано для колл-центров более 10 операторов."),
            ],
            CancellationToken.None);

        var rows = await new ProductRequirementQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        Assert.Equal(2, rows.Count);
        Assert.Equal(SolutionRequirementKind.Requirement, rows[0].Kind);
        Assert.Equal("Нужна CRM Битрикс24.", rows[0].Text);
        Assert.Equal(SolutionRequirementKind.Recommendation, rows[1].Kind);
    }

    [Fact]
    public async Task SetRequirementsAsync_SecondCall_ReplacesWithoutDuplicates()
    {
        var (db, product) = await SeedAsync();
        var service = CreateService(db);
        await service.SetRequirementsAsync(
            product.Id, [new SolutionRequirementDraft(SolutionRequirementKind.Requirement, "Первое")], CancellationToken.None);

        await service.SetRequirementsAsync(
            product.Id, [new SolutionRequirementDraft(SolutionRequirementKind.Recommendation, "Второе")], CancellationToken.None);

        var rows = await new ProductRequirementQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        var row = Assert.Single(rows);
        Assert.Equal("Второе", row.Text);
    }

    [Fact]
    public async Task SetRequirementsAsync_EmptyText_IsRejected()
    {
        var (db, product) = await SeedAsync();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService(db).SetRequirementsAsync(
                product.Id, [new SolutionRequirementDraft(SolutionRequirementKind.Requirement, "   ")], CancellationToken.None));

        var rows = await new ProductRequirementQueries(db).GetForProductAsync(product.Id, CancellationToken.None);
        Assert.Empty(rows);
    }

    [Fact]
    public async Task SetRequirementsAsync_MissingProduct_Throws()
    {
        var (db, _) = await SeedAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CreateService(db).SetRequirementsAsync(
                999_999, [new SolutionRequirementDraft(SolutionRequirementKind.Requirement, "Текст")], CancellationToken.None));
    }

    [Fact]
    public async Task SetRequirementsAsync_InvalidatesProductCache()
    {
        var (db, product) = await SeedAsync();
        var invalidator = new FakeInvalidator();
        var service = new ProductRequirementsService(db, invalidator);

        await service.SetRequirementsAsync(
            product.Id, [new SolutionRequirementDraft(SolutionRequirementKind.Requirement, "Текст")], CancellationToken.None);

        Assert.Equal("crm-bot", invalidator.ProductSlug);
    }

    private sealed class FakeInvalidator : ICatalogCacheInvalidator
    {
        public string? ProductSlug { get; private set; }

        public Task InvalidateProductAsync(
            string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
            CancellationToken cancellationToken)
        {
            ProductSlug = productSlug;
            return Task.CompletedTask;
        }

        public Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSellerStateAsync(
            string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateAllAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateSiteAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidatePageAsync(string slug, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task InvalidateHomeAsync(CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
