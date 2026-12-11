using Market.Application;
using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class CatalogQueriesCharacteristicFilterTests : InfrastructureTestBase
{
    private sealed record Fixture(
        int CategoryId, int PolarizationId, int VerticalId, int HorizontalId,
        int NoParametersProductId);

    [Fact]
    public async Task QueryAsync_FiltersByCharacteristicValue_LeavesOnlyMatchingProduct()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var query = new CatalogQuery(
            CategoryId: f.CategoryId,
            Parameters: [new CatalogParameterFilter(f.PolarizationId, "Вертикальная")]);
        var result = await queries.QueryAsync(query, 1, CancellationToken.None);

        Assert.Equal([f.VerticalId], result.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task QueryAsync_SameCharacteristicSeveralValues_CombinesWithOr()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var query = new CatalogQuery(
            CategoryId: f.CategoryId,
            Parameters:
            [
                new CatalogParameterFilter(f.PolarizationId, "Вертикальная"),
                new CatalogParameterFilter(f.PolarizationId, "Горизонтальная"),
            ]);
        var result = await queries.QueryAsync(query, 1, CancellationToken.None);

        Assert.Equal(
            new[] { f.VerticalId, f.HorizontalId }.OrderBy(id => id),
            result.Items.Select(p => p.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task GetFacetsAsync_ListsCharacteristicValuesWithCounts_OnlyFilledOnes()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var facets = await queries.GetFacetsAsync(new CatalogQuery(CategoryId: f.CategoryId), CancellationToken.None);

        var polarization = Assert.Single(facets.Characteristics);
        Assert.Equal("Поляризация", polarization.Name);
        Assert.Equal(2, polarization.Values.Count);
        Assert.Equal(1, polarization.Values.Single(v => v.Value == "Вертикальная").Count);
        Assert.Equal(1, polarization.Values.Single(v => v.Value == "Горизонтальная").Count);
    }

    [Fact]
    public async Task GetFacetsAsync_NoCharacteristics_WhenCategoryHasNoParameters()
    {
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N");
        var category = new Category(Slug.Create("chr-empty-" + suffix), "Категория без характеристик", 0);
        var seller = new Seller(Slug.Create("chr-empty-seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("chr-empty-product-" + suffix), seller, category, "Товар", "SKU", "Кратко", "<p>Полно</p>", 10000, 3);
        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.Add(product);
        await setup.SaveChangesAsync(CancellationToken.None);

        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var facets = await queries.GetFacetsAsync(new CatalogQuery(CategoryId: category.Id), CancellationToken.None);

        Assert.Empty(facets.Characteristics);
    }

    [Fact]
    public async Task GetFacetsAsync_NoCategory_DoesNotComputeCharacteristics()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var facets = await queries.GetFacetsAsync(new CatalogQuery(), CancellationToken.None);

        Assert.Empty(facets.Characteristics);
    }

    private static async Task<Fixture> SeedAsync()
    {
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N");

        var dictionary = new Dictionary("characteristics-" + suffix, "Характеристики");
        var polarization = dictionary.AddValue("Поляризация");
        setup.Dictionaries.Add(dictionary);
        await setup.SaveChangesAsync(CancellationToken.None);

        var category = new Category(Slug.Create("chr-cat-" + suffix), "Антенны", 0);
        var seller = new Seller(Slug.Create("chr-seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером");

        var vertical = new Product(
            Slug.Create("chr-vert-" + suffix), seller, category, "Антенна вертикальная", "SKU-V",
            "Кратко", "<p>Полно</p>", 10000, 3);
        vertical.AddParameter(polarization, "Вертикальная");

        var horizontal = new Product(
            Slug.Create("chr-horiz-" + suffix), seller, category, "Антенна горизонтальная", "SKU-H",
            "Кратко", "<p>Полно</p>", 12000, 3);
        horizontal.AddParameter(polarization, "Горизонтальная");

        var noParameters = new Product(
            Slug.Create("chr-none-" + suffix), seller, category, "Антенна без характеристик", "SKU-N",
            "Кратко", "<p>Полно</p>", 15000, 3);

        setup.Categories.Add(category);
        setup.Sellers.Add(seller);
        setup.Products.AddRange(vertical, horizontal, noParameters);
        await setup.SaveChangesAsync(CancellationToken.None);

        return new Fixture(category.Id, polarization.Id, vertical.Id, horizontal.Id, noParameters.Id);
    }
}
