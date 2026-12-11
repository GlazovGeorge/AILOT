using Market.Application;
using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class CatalogQueriesFilterTests : InfrastructureTestBase
{
    private sealed record Fixture(int CategoryId, int SellerAId, int SellerBId, int CheapId, int MidId, int DearId, int OutOfStockId, int MadeToOrderId);

    [Fact]
    public async Task QueryAsync_FiltersBySellerPriceAndAvailability()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var bySeller = await queries.QueryAsync(new CatalogQuery(CategoryId: f.CategoryId, SellerId: f.SellerBId), 1, CancellationToken.None);
        Assert.Equal([f.DearId, f.MadeToOrderId], bySeller.Items.Select(p => p.Id).OrderBy(id => id));

        var byPrice = await queries.QueryAsync(new CatalogQuery(CategoryId: f.CategoryId, MinPriceKopecks: 20000, MaxPriceKopecks: 30000), 1, CancellationToken.None);
        Assert.Equal([f.MidId, f.OutOfStockId], byPrice.Items.Select(p => p.Id).OrderBy(id => id));

        var orderable = await queries.QueryAsync(new CatalogQuery(CategoryId: f.CategoryId, OrderableOnly: true), 1, CancellationToken.None);
        Assert.DoesNotContain(orderable.Items, p => p.Id == f.OutOfStockId);
        Assert.Contains(orderable.Items, p => p.Id == f.MadeToOrderId);
    }

    [Fact]
    public async Task QueryAsync_SortsByPriceAndNewest()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);
        var scope = new CatalogQuery(CategoryId: f.CategoryId);

        var asc = await queries.QueryAsync(scope with { Sort = CatalogSort.PriceAsc }, 1, CancellationToken.None);
        Assert.Equal(asc.Items.Select(p => p.PriceKopecks).OrderBy(x => x), asc.Items.Select(p => p.PriceKopecks));

        var desc = await queries.QueryAsync(scope with { Sort = CatalogSort.PriceDesc }, 1, CancellationToken.None);
        Assert.Equal(f.DearId, desc.Items[0].Id);

        var newest = await queries.QueryAsync(scope with { Sort = CatalogSort.Newest }, 1, CancellationToken.None);
        Assert.Equal(newest.Items.Select(p => p.Id).OrderByDescending(x => x), newest.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task GetFacetsAsync_CountsSellersAndBoundsWithoutSellerAndPriceFilter()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var facets = await queries.GetFacetsAsync(
            new CatalogQuery(CategoryId: f.CategoryId, SellerId: f.SellerAId, MinPriceKopecks: 20000), CancellationToken.None);

        Assert.Equal(2, facets.TotalCount);                       // продавец A с ценой ≥ 200 ₽: средний и без остатка
        Assert.Equal(10000, facets.MinPriceKopecks);              // границы — по срезу без фильтра цены и продавца
        Assert.Equal(50000, facets.MaxPriceKopecks);
        Assert.Equal(2, facets.Sellers.Count);                    // оба продавца, не только выбранный
        Assert.Equal(3, facets.Sellers.Single(s => s.Id == f.SellerAId).Count);
        Assert.Equal(2, facets.Sellers.Single(s => s.Id == f.SellerBId).Count);
    }

    [Fact]
    public async Task QueryAsync_FiltersByManufacturer()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var byManufacturer = await queries.QueryAsync(
            new CatalogQuery(CategoryId: f.CategoryId, Manufacturer: "Гагаринг"), 1, CancellationToken.None);

        Assert.Equal([f.CheapId, f.MidId], byManufacturer.Items.Select(p => p.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task GetFacetsAsync_CountsManufacturersWithoutManufacturerFilter()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var facets = await queries.GetFacetsAsync(
            new CatalogQuery(CategoryId: f.CategoryId, Manufacturer: "Гагаринг"), CancellationToken.None);

        // Список — по срезу без фильтра производителя (что ещё можно выбрать), товар без
        // производителя (madeToOrder) в списке не участвует.
        Assert.Equal(2, facets.Manufacturers.Count);
        Assert.Equal(2, facets.Manufacturers.Single(m => m.Name == "Гагаринг").Count);
        Assert.Equal(1, facets.Manufacturers.Single(m => m.Name == "ИЦ Звезда").Count);
    }

    private static async Task<Fixture> SeedAsync()
    {
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N");
        var category = new Category(Slug.Create("flt-cat-" + suffix), "Категория", 0);
        var sellerA = new Seller(Slug.Create("flt-a-" + suffix), "Продавец А", "Описание", "Наличные", "Курьером");
        var sellerB = new Seller(Slug.Create("flt-b-" + suffix), "Продавец Б", "Описание", "Наличные", "Курьером");

        Product Make(string slug, Seller seller, long price, int stock) =>
            new(Slug.Create($"flt-{slug}-{suffix}"), seller, category, "Товар " + slug, slug, "Кратко", "<p>Полно</p>", price, stock);

        var cheap = Make("cheap", sellerA, 10000, 5);
        cheap.SetManufacturer("Гагаринг");
        var mid = Make("mid", sellerA, 25000, 5);
        mid.SetManufacturer("Гагаринг");
        var outOfStock = Make("out", sellerA, 30000, 0);
        outOfStock.SetManufacturer("ИЦ Звезда");
        var dear = Make("dear", sellerB, 50000, 1);
        var madeToOrder = Make("mto", sellerB, 40000, 0);
        madeToOrder.SetAvailability(AvailabilityMode.MadeToOrder, 30);

        setup.Categories.Add(category);
        setup.Sellers.AddRange(sellerA, sellerB);
        setup.Products.AddRange(cheap, mid, outOfStock, dear, madeToOrder);
        await setup.SaveChangesAsync(CancellationToken.None);

        return new Fixture(category.Id, sellerA.Id, sellerB.Id, cheap.Id, mid.Id, dear.Id, outOfStock.Id, madeToOrder.Id);
    }
}
