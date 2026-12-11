using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class CatalogQueriesHiddenByOwnerTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetCatalogAsync_ExcludesProductHiddenByOwner()
    {
        var productId = await SeedHiddenProductAsync();

        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var page = await queries.GetCatalogAsync(1, CancellationToken.None);

        Assert.DoesNotContain(page.Items, p => p.Id == productId);
    }

    [Fact]
    public async Task GetProductAsync_ProductHiddenByOwner_ReturnsNull()
    {
        var productId = await SeedHiddenProductAsync();
        await using var setupDb = TestDbContextFactory.Create();
        var product = await setupDb.Products.FindAsync(productId);
        var productSlug = product!.Slug.Value;

        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        Assert.Null(await queries.GetProductAsync(productSlug, CancellationToken.None));
    }

    private static async Task<int> SeedHiddenProductAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var category = new Category(Slug.Create("cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("catalog-hidden-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание",
            "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("catalog-hidden-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар",
            "SKU-HIDDEN", "Кратко", "<p>Полно</p>", 10000, 3);
        product.HideByOwner("Тестовая причина.");

        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.Add(product);
        await setup.SaveChangesAsync(CancellationToken.None);

        return product.Id;
    }
}
