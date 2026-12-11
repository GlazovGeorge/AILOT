using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Catalog;

public class DictionaryAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task AddValueAsync_ValidValue_AppendsToDictionary()
    {
        var dictionaryId = await SeedDictionaryAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var result = await service.AddValueAsync(dictionaryId, "Цвет", "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.Contains(details!.Values, v => v.Value == "Цвет" && v.IsActive);
    }

    [Fact]
    public async Task AddValueAsync_EmptyValue_ReturnsFailure()
    {
        var dictionaryId = await SeedDictionaryAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var result = await service.AddValueAsync(dictionaryId, " ", "owner-1", "Владелец", CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task RenameValueAsync_ValidValue_UpdatesValue()
    {
        var (dictionaryId, valueId) = await SeedDictionaryWithValueAsync("Цвет");

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var result = await service.RenameValueAsync(dictionaryId, valueId, "Оттенок", "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.Contains(details!.Values, v => v.Value == "Оттенок");
    }

    [Fact]
    public async Task DeactivateThenActivateValueAsync_TogglesIsActive()
    {
        var (dictionaryId, valueId) = await SeedDictionaryWithValueAsync("Цвет");

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        await service.DeactivateValueAsync(dictionaryId, valueId, "owner-1", "Владелец", CancellationToken.None);
        var afterDeactivate = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.False(afterDeactivate!.Values.Single().IsActive);

        await service.ActivateValueAsync(dictionaryId, valueId, "owner-1", "Владелец", CancellationToken.None);
        var afterActivate = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.True(afterActivate!.Values.Single().IsActive);
    }

    [Fact]
    public async Task MoveValueUpAsync_SecondValue_SwapsOrderWithFirst()
    {
        var dictionaryId = await SeedDictionaryAsync();
        await using (var setup = TestDbContextFactory.Create())
        {
            var service = new DictionaryAdminService(setup, new NoOpAuditLog());
            await service.AddValueAsync(dictionaryId, "Цвет", "owner-1", "Владелец", CancellationToken.None);
            await service.AddValueAsync(dictionaryId, "Материал", "owner-1", "Владелец", CancellationToken.None);
        }

        await using var db = TestDbContextFactory.Create();
        var readService = new DictionaryAdminService(db, new NoOpAuditLog());
        var before = await readService.GetAsync(dictionaryId, CancellationToken.None);
        var second = before!.Values.Single(v => v.Value == "Материал");

        var result = await readService.MoveValueUpAsync(dictionaryId, second.Id, CancellationToken.None);

        Assert.True(result.Succeeded);
        var after = await readService.GetAsync(dictionaryId, CancellationToken.None);
        Assert.Equal("Материал", after!.Values.OrderBy(v => v.Order).First().Value);
    }

    [Fact]
    public async Task DeleteValueAsync_UnusedValue_Succeeds()
    {
        var (dictionaryId, valueId) = await SeedDictionaryWithValueAsync("Цвет");

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var result = await service.DeleteValueAsync(dictionaryId, valueId, "owner-1", "Владелец", CancellationToken.None);

        Assert.True(result.Succeeded);
        var details = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.Empty(details!.Values);
    }

    [Fact]
    public async Task DeleteValueAsync_ValueUsedByProductParameter_ReturnsFailureWithUsageCount()
    {
        var (dictionaryId, valueId) = await SeedDictionaryWithValueAsync("Цвет");
        await SeedProductParameterUsingCharacteristicAsync(valueId);

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var result = await service.DeleteValueAsync(dictionaryId, valueId, "owner-1", "Владелец", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Contains('1'));

        var details = await service.GetAsync(dictionaryId, CancellationToken.None);
        Assert.Single(details!.Values);
    }

    [Fact]
    public async Task GetAsync_ReportsUsageCountPerValue()
    {
        var (dictionaryId, valueId) = await SeedDictionaryWithValueAsync("Цвет");
        await SeedProductParameterUsingCharacteristicAsync(valueId);

        await using var db = TestDbContextFactory.Create();
        var service = new DictionaryAdminService(db, new NoOpAuditLog());

        var details = await service.GetAsync(dictionaryId, CancellationToken.None);

        Assert.Equal(1, details!.Values.Single().UsageCount);
    }

    private static async Task<int> SeedDictionaryAsync()
    {
        await using var db = TestDbContextFactory.Create();
        var dictionary = new Dictionary("characteristics-" + Guid.NewGuid().ToString("N"), "Характеристики");
        db.Dictionaries.Add(dictionary);
        await db.SaveChangesAsync(CancellationToken.None);
        return dictionary.Id;
    }

    private static async Task<(int DictionaryId, int ValueId)> SeedDictionaryWithValueAsync(string value)
    {
        await using var db = TestDbContextFactory.Create();
        var dictionary = new Dictionary("characteristics-" + Guid.NewGuid().ToString("N"), "Характеристики");
        var dictionaryValue = dictionary.AddValue(value);
        db.Dictionaries.Add(dictionary);
        await db.SaveChangesAsync(CancellationToken.None);
        return (dictionary.Id, dictionaryValue.Id);
    }

    private static async Task SeedProductParameterUsingCharacteristicAsync(int characteristicId)
    {
        await using var db = TestDbContextFactory.Create();
        var characteristic = await db.DictionaryValues.FirstAsync(v => v.Id == characteristicId);
        var category = new Category(Slug.Create("dict-cat-" + Guid.NewGuid().ToString("N")), "Категория", 0);
        var seller = new Seller(
            Slug.Create("dict-seller-" + Guid.NewGuid().ToString("N")), "Продавец", "Описание", "Наличные", "Курьером");
        var product = new Product(
            Slug.Create("dict-product-" + Guid.NewGuid().ToString("N")), seller, category, "Товар", "SKU-DICT",
            "Кратко", "<p>Полно</p>", 10000, 3);
        product.AddParameter(characteristic, "Значение");

        db.Categories.Add(category);
        db.Sellers.Add(seller);
        db.Products.Add(product);
        await db.SaveChangesAsync(CancellationToken.None);
    }
}
