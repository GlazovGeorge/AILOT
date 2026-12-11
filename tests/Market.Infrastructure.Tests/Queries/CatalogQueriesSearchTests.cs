using Market.Application;
using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

/// <summary>
/// Под локалью кластера <c>C</c> <c>ILIKE</c> не сворачивает регистр кириллицы без ICU-коллации
/// на самой колонке — покупатель, набравший «юрка», не находил «Детектор ЮРКА 1.2». Тест
/// краснеет, если коллацию убрать из <c>ProductConfiguration</c>.
/// </summary>
public class CatalogQueriesSearchTests : InfrastructureTestBase
{
    [Fact]
    public async Task SearchAsync_FindsProductRegardlessOfCyrillicQueryCase()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var productId = await SeedProductAsync(suffix, $"Детектор портативный ЮРКА-{suffix} 1.2");

        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var lower = await queries.SearchAsync($"юрка-{suffix}", 1, CancellationToken.None);
        var mixed = await queries.SearchAsync($"ЮрКа-{suffix}", 1, CancellationToken.None);
        var upper = await queries.SearchAsync($"ЮРКА-{suffix}", 1, CancellationToken.None);

        Assert.Contains(lower.Items, p => p.Id == productId);
        Assert.Contains(mixed.Items, p => p.Id == productId);
        Assert.Contains(upper.Items, p => p.Id == productId);
    }

    private static async Task<int> SeedProductAsync(string suffix, string name)
    {
        await using var db = TestDbContextFactory.Create();
        var category = new Category(Slug.Create("search-cat-" + suffix), "Категория " + suffix, 0);
        var seller = new Seller(
            Slug.Create("search-seller-" + suffix), "Продавец " + suffix, "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("search-prod-" + suffix), seller, category, name, "sku-" + suffix,
            "Кратко", "<p>Полно</p>", 10000, 5);

        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);

        return product.Id;
    }
}
