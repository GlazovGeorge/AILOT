using Market.Domain;
using Market.Infrastructure.Queries;
using Market.Infrastructure.Tests.Persistence;

namespace Market.Infrastructure.Tests.Queries;

public class SearchSuggestQueriesTests : InfrastructureTestBase
{
    private sealed record Fixture(string Word, int MatchingProductId, int OtherWordMatchId);

    [Fact]
    public async Task SuggestAsync_MatchesStartOfNameAndStartOfWord()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new SearchSuggestQueries(db);

        var result = await queries.SuggestAsync(f.Word, CancellationToken.None);

        Assert.Equal(2, result.Products.Count);
        Assert.Contains(result.Products, p => p.Slug.Contains("match1"));
        Assert.Contains(result.Products, p => p.Slug.Contains("match2"));
    }

    /// <summary>
    /// Без ICU-коллации на <c>Products.Name</c> подсказки не находят кириллицу в другом регистре
    /// под локалью кластера <c>C</c>.
    /// </summary>
    [Fact]
    public async Task SuggestAsync_MatchesRegardlessOfCyrillicQueryCase()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        await SeedSingleProductAsync(suffix, $"Детектор ЮРКА-{suffix} 1.2");

        await using var db = TestDbContextFactory.Create();
        var queries = new SearchSuggestQueries(db);

        var lower = await queries.SuggestAsync($"юрка-{suffix}", CancellationToken.None);
        var mixed = await queries.SuggestAsync($"ЮрКа-{suffix}", CancellationToken.None);
        var upper = await queries.SuggestAsync($"ЮРКА-{suffix}", CancellationToken.None);

        Assert.Contains(lower.Products, p => p.Slug.Contains("suggest-" + suffix));
        Assert.Contains(mixed.Products, p => p.Slug.Contains("suggest-" + suffix));
        Assert.Contains(upper.Products, p => p.Slug.Contains("suggest-" + suffix));
    }

    private static async Task SeedSingleProductAsync(string suffix, string name)
    {
        await using var db = TestDbContextFactory.Create();
        var category = new Category(Slug.Create("suggest-cat-" + suffix), "Категория " + suffix, 0);
        var seller = new Seller(
            Slug.Create("suggest-seller-" + suffix), "Продавец " + suffix, "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("suggest-" + suffix), seller, category, name, "sku-" + suffix,
            "Кратко", "<p>Полно</p>", 10000, 5);

        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>
    /// Без ICU-коллации на <c>Categories.Name</c>/<c>Sellers.Name</c> подсказки не находят
    /// категорию и продавца по имени в другом регистре кириллицы под локалью кластера <c>C</c> —
    /// обе колонки задеты той же миграцией, что и товар, но своего регресса до этого теста не
    /// имели (продуктовый тест выше их не проверяет).
    /// </summary>
    [Fact]
    public async Task SuggestAsync_MatchesCategoryAndSellerRegardlessOfCyrillicQueryCase()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = new Category(Slug.Create("suggest-cc-" + suffix), $"Юрка-{suffix} детекторы", 0);
        var seller = new Seller(
            Slug.Create("suggest-sc-" + suffix), $"Юрка-{suffix} техника", "Описание", "Наличные", "Курьером");

        await using (var db = TestDbContextFactory.Create())
        {
            db.Categories.Add(category);
            db.Sellers.Add(seller);
            await db.SaveChangesAsync(CancellationToken.None);
        }

        await using var readDb = TestDbContextFactory.Create();
        var queries = new SearchSuggestQueries(readDb);

        var lower = await queries.SuggestAsync($"юрка-{suffix}", CancellationToken.None);
        var upper = await queries.SuggestAsync($"ЮРКА-{suffix}", CancellationToken.None);

        Assert.Contains(lower.Categories, c => c.Slug.Contains("suggest-cc-" + suffix));
        Assert.Contains(lower.Sellers, s => s.Slug.Contains("suggest-sc-" + suffix));
        Assert.Contains(upper.Categories, c => c.Slug.Contains("suggest-cc-" + suffix));
        Assert.Contains(upper.Sellers, s => s.Slug.Contains("suggest-sc-" + suffix));
    }

    [Fact]
    public async Task SuggestAsync_ExcludesInactiveHiddenAndOtherProducts()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new SearchSuggestQueries(db);

        var result = await queries.SuggestAsync(f.Word, CancellationToken.None);

        Assert.DoesNotContain(result.Products, p => p.Slug.Contains("inactive"));
        Assert.DoesNotContain(result.Products, p => p.Slug.Contains("hidden"));
        Assert.DoesNotContain(result.Products, p => p.Slug.Contains("nomatch"));
    }

    [Fact]
    public async Task SuggestAsync_ReturnsMatchingCategoryAndSeller()
    {
        var f = await SeedAsync();
        await using var db = TestDbContextFactory.Create();
        var queries = new SearchSuggestQueries(db);

        var result = await queries.SuggestAsync(f.Word, CancellationToken.None);

        Assert.Single(result.Categories);
        Assert.Single(result.Sellers);
    }

    private static async Task<Fixture> SeedAsync()
    {
        await using var setup = TestDbContextFactory.Create();
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var word = "юр" + suffix;

        var category = new Category(Slug.Create("cat-" + suffix), $"Категория {word}детекторы", 0);
        var otherCategory = new Category(Slug.Create("other-cat-" + suffix), "Другая категория " + suffix, 1);
        var seller = new Seller(Slug.Create("seller-" + suffix), $"Продавец {word}ский", "Описание", "Наличные", "Курьером");
        var otherSeller = new Seller(Slug.Create("other-seller-" + suffix), "Другой продавец " + suffix, "Описание", "Наличные", "Курьером");

        Product Make(string suffixSlug, string name, Seller productSeller, Category productCategory) =>
            new(Slug.Create($"prod-{suffixSlug}-{suffix}"), productSeller, productCategory, name, suffixSlug,
                "Кратко", "<p>Полно</p>", 10000, 5);

        var match1 = Make("match1", $"Детектор {word}ка 1.2", seller, category);
        var match2 = Make("match2", $"{word}ка портативная", seller, category);
        var noMatch = Make("nomatch", "Совсем другое название " + suffix, seller, category);
        var inactive = Make("inactive", $"Неактивный {word}ка товар", seller, category);
        inactive.Deactivate();
        var hidden = Make("hidden", $"Скрытый {word}ка товар", seller, category);
        hidden.HideByOwner("проверка");

        setup.Categories.AddRange(category, otherCategory);
        setup.Sellers.AddRange(seller, otherSeller);
        setup.Products.AddRange(match1, match2, noMatch, inactive, hidden);
        await setup.SaveChangesAsync(CancellationToken.None);

        return new Fixture(word, match1.Id, match2.Id);
    }
}
