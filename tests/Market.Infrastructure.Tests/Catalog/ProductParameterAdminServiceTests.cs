using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Catalog;

public class ProductParameterAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task GetAsync_ProductOfAnotherSeller_ReturnsNull()
    {
        var (_, productId, _) = await SeedSellerProductAndCharacteristicAsync();
        var otherSellerUserId = "seller-other-" + Guid.NewGuid().ToString("N");

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        Assert.Null(await service.GetAsync(otherSellerUserId, productId, CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_ListsAvailableCharacteristicsExcludingAlreadyUsedOnes()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using var setup = TestDbContextFactory.Create();
        var setupService = new ProductParameterAdminService(setup, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await setupService.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var view = await service.GetAsync(sellerUserId, productId, CancellationToken.None);

        Assert.Single(view!.Parameters);
        Assert.DoesNotContain(view.AvailableCharacteristics, c => c.Id == characteristicId);
    }

    [Fact]
    public async Task CreateAsync_ValidData_AddsParameter()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.Success, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_SameCharacteristicTwice_ReturnsValidationFailed()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using (var first = TestDbContextFactory.Create())
        {
            var service = new ProductParameterAdminService(first, new NoOpCacheInvalidator(), new NoOpAuditLog());
            await service.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);
        }

        await using var second = TestDbContextFactory.Create();
        var secondService = new ProductParameterAdminService(second, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var result = await secondService.CreateAsync(sellerUserId, productId, characteristicId, "Синий", CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.ValidationFailed, result.Outcome);
    }

    [Fact]
    public async Task CreateAsync_ProductOfAnotherSeller_ReturnsNotFound()
    {
        var (_, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();
        var otherSellerUserId = "seller-other-" + Guid.NewGuid().ToString("N");

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.CreateAsync(otherSellerUserId, productId, characteristicId, "Красный", CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.NotFound, result.Outcome);
    }

    [Fact]
    public async Task UpdateAsync_ValidRowVersion_UpdatesValue()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await service.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);
        var before = await service.GetAsync(sellerUserId, productId, CancellationToken.None);
        var parameter = before!.Parameters.Single();

        var result = await service.UpdateAsync(
            sellerUserId, productId, parameter.Id, "Синий", parameter.RowVersion, CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.Success, result.Outcome);
        var after = await service.GetAsync(sellerUserId, productId, CancellationToken.None);
        Assert.Equal("Синий", after!.Parameters.Single().Value);
    }

    [Fact]
    public async Task UpdateAsync_StaleRowVersion_ReturnsConflict()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using var setup = TestDbContextFactory.Create();
        var setupService = new ProductParameterAdminService(setup, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await setupService.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);
        var stale = (await setupService.GetAsync(sellerUserId, productId, CancellationToken.None))!.Parameters.Single();

        // Меняем запись в обход сервиса — тот же приём, что CategoryAdminServiceTests для устаревшего xmin.
        await using (var mutator = TestDbContextFactory.Create())
        {
            var product = await mutator.Products
                .Include(p => p.Parameters)
                .FirstAsync(p => p.Id == productId, CancellationToken.None);
            var parameter = product.Parameters.Single();
            product.UpdateParameterValue(parameter, "Опоздавшее значение");
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        var result = await service.UpdateAsync(
            sellerUserId, productId, stale.Id, "Синий", stale.RowVersion, CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.Conflict, result.Outcome);
    }

    [Fact]
    public async Task DeleteAsync_ExistingParameter_RemovesIt()
    {
        var (sellerUserId, productId, characteristicId) = await SeedSellerProductAndCharacteristicAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await service.CreateAsync(sellerUserId, productId, characteristicId, "Красный", CancellationToken.None);
        var parameter = (await service.GetAsync(sellerUserId, productId, CancellationToken.None))!.Parameters.Single();

        var result = await service.DeleteAsync(sellerUserId, productId, parameter.Id, CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.Success, result.Outcome);
        var after = await service.GetAsync(sellerUserId, productId, CancellationToken.None);
        Assert.Empty(after!.Parameters);
    }

    [Fact]
    public async Task MoveUpAsync_SecondParameter_SwapsOrderWithFirst()
    {
        var (sellerUserId, productId, firstCharacteristicId) = await SeedSellerProductAndCharacteristicAsync();
        var secondCharacteristicId = await SeedAdditionalCharacteristicAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new ProductParameterAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());
        await service.CreateAsync(sellerUserId, productId, firstCharacteristicId, "Красный", CancellationToken.None);
        await service.CreateAsync(sellerUserId, productId, secondCharacteristicId, "Сталь", CancellationToken.None);

        var before = await service.GetAsync(sellerUserId, productId, CancellationToken.None);
        var second = before!.Parameters.Single(p => p.CharacteristicId == secondCharacteristicId);

        var result = await service.MoveUpAsync(sellerUserId, productId, second.Id, CancellationToken.None);

        Assert.Equal(ProductParameterOutcome.Success, result.Outcome);
        var after = await service.GetAsync(sellerUserId, productId, CancellationToken.None);
        Assert.Equal(secondCharacteristicId, after!.Parameters.First().CharacteristicId);
    }

    private static async Task<(string SellerUserId, int ProductId, int CharacteristicId)> SeedSellerProductAndCharacteristicAsync()
    {
        await using var db = TestDbContextFactory.Create();

        // Ключ ровно "characteristics" — ProductParameterAdminService фильтрует характеристики по
        // этому литералу (тот же ключ, что заводит DictionarySeeder); база усекается перед каждым
        // тестом (DatabaseCleaner), так что коллизии между тестами нет.
        var dictionary = new Dictionary("characteristics", "Характеристики");
        var characteristic = dictionary.AddValue("Цвет");

        var category = new Category(Slug.Create("param-cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var sellerUserId = "seller-" + Guid.NewGuid().ToString("N");
        var seller = Seller.Register(
            Slug.Create("param-seller-" + Guid.NewGuid().ToString("N")), "Продавец параметров", "Описание", sellerUserId);
        var product = new Product(
            Slug.Create("param-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар с параметрами",
            "SKU-PARAM", "Кратко", "<p>Полно</p>", 10000, 3);

        db.Dictionaries.Add(dictionary);
        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);

        return (sellerUserId, product.Id, characteristic.Id);
    }

    private static async Task<int> SeedAdditionalCharacteristicAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var dictionary = await db.Dictionaries.Include(d => d.Values).FirstAsync(CancellationToken.None);
        var value = dictionary.AddValue("Материал");
        await db.SaveChangesAsync(CancellationToken.None);
        return value.Id;
    }

    // Та же копия, что ProductConsoleServiceTests — своя реализация в каждом тестовом файле, не общий класс.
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
