using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class CatalogQueriesCategoryCountsTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetCategoryProductCountsAsync_CountsOnlyVisibleProducts_SkipsEmptyCategories()
    {
        int filledCategoryId, emptyCategoryId;
        await using (var setup = TestDbContextFactory.Create())
        {
            var suffix = Guid.NewGuid().ToString("N");
            var filled = new Category(Slug.Create("counts-filled-" + suffix), "С товарами", 0);
            var empty = new Category(Slug.Create("counts-empty-" + suffix), "Без товаров", 1);
            var seller = new Seller(Slug.Create("counts-seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером");

            var visibleA = new Product(Slug.Create("counts-a-" + suffix), seller, filled, "А", "A", "Кратко", "<p>Полно</p>", 1000, 1);
            var visibleB = new Product(Slug.Create("counts-b-" + suffix), seller, filled, "Б", "B", "Кратко", "<p>Полно</p>", 1000, 1);
            var inactive = new Product(Slug.Create("counts-c-" + suffix), seller, filled, "В", "C", "Кратко", "<p>Полно</p>", 1000, 1);
            inactive.Deactivate();
            var hidden = new Product(Slug.Create("counts-d-" + suffix), seller, filled, "Г", "D", "Кратко", "<p>Полно</p>", 1000, 1);
            hidden.HideByOwner("Скрыт владельцем.");

            setup.Categories.AddRange(filled, empty);
            setup.Sellers.Add(seller);
            setup.Products.AddRange(visibleA, visibleB, inactive, hidden);
            await setup.SaveChangesAsync(CancellationToken.None);
            filledCategoryId = filled.Id;
            emptyCategoryId = empty.Id;
        }

        await using var db = TestDbContextFactory.Create();
        var queries = new CatalogQueries(db);

        var counts = await queries.GetCategoryProductCountsAsync(CancellationToken.None);

        Assert.Equal(2, counts[filledCategoryId]);
        Assert.False(counts.ContainsKey(emptyCategoryId));
    }
}
