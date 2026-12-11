using Market.Application;
using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.ConsoleAdmin;
using Market.Infrastructure.Tests.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Tests.Catalog;

public class CategoryAdminServiceTests : InfrastructureTestBase
{
    [Fact]
    public async Task UpdateAsync_MoveUnderAnotherCategory_SetsParent()
    {
        var (parentId, childId) = await SeedParentAndChildAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var child = await service.GetAsync(childId, CancellationToken.None);
        var result = await service.UpdateAsync(
            childId, child!.Name, child.Slug, child.DisplayOrder, parentId, child.RowVersion, "user-1", "Тест",
            CancellationToken.None);

        Assert.True(result.Succeeded);
        var updated = await service.GetAsync(childId, CancellationToken.None);
        Assert.Equal(parentId, updated!.ParentId);
    }

    [Fact]
    public async Task UpdateAsync_ParentIsOwnDescendant_ReturnsFailureWithoutThrowing()
    {
        var (parentId, childId) = await SeedParentAndChildAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        // Пытаемся сделать родителя потомком его же ребёнка — цикл через цепочку предков,
        // не прямой (parent != parent).
        var parent = await service.GetAsync(parentId, CancellationToken.None);
        var result = await service.UpdateAsync(
            parentId, parent!.Name, parent.Slug, parent.DisplayOrder, childId, parent.RowVersion, "user-1", "Тест",
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.NotEmpty(result.Errors);

        var stillParent = await service.GetAsync(parentId, CancellationToken.None);
        Assert.Null(stillParent!.ParentId);
    }

    [Fact]
    public async Task CreateAsync_Succeeds_WritesAuditEntry()
    {
        var unique = Guid.NewGuid().ToString("N");
        var name = "Категория " + unique;

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new AuditLogService(db));

        var result = await service.CreateAsync(name, string.Empty, 0, null, "user-1", "Тест", CancellationToken.None);

        Assert.True(result.Succeeded);
        var entry = await db.AuditEntries.SingleAsync(e => e.ObjectId == result.CreatedId!.Value.ToString());
        Assert.Equal("CategoryCreate", entry.Action);
    }

    [Fact]
    public async Task UpdateAsync_ConcurrencyConflict_WritesNoAuditEntry()
    {
        var (parentId, childId) = await SeedParentAndChildAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new AuditLogService(db));
        var child = await service.GetAsync(childId, CancellationToken.None);

        // Меняем строку в обход сервиса — тот же приём, что для конфликта xmin в других тестах.
        await using (var mutator = TestDbContextFactory.Create())
        {
            var category = await mutator.Categories.FindAsync([childId], CancellationToken.None);
            category!.UpdateDetails("Кто-то успел раньше", category.DisplayOrder);
            await mutator.SaveChangesAsync(CancellationToken.None);
        }

        var countBefore = await db.AuditEntries.CountAsync(e => e.ObjectType == "Category" && e.ObjectId == childId.ToString());
        var result = await service.UpdateAsync(
            childId, "Опоздавшее имя", child!.Slug, child.DisplayOrder, parentId, child.RowVersion, "user-1", "Тест",
            CancellationToken.None);

        Assert.True(result.Conflict);
        var countAfter = await db.AuditEntries.CountAsync(e => e.ObjectType == "Category" && e.ObjectId == childId.ToString());
        Assert.Equal(countBefore, countAfter);
    }

    [Fact]
    public async Task MoveUpAsync_ThenMoveDownAsync_RoundTripsOrderAmongSiblings()
    {
        var (firstId, secondId) = await SeedTwoSiblingsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var upResult = await service.MoveUpAsync(secondId, CancellationToken.None);
        Assert.True(upResult.Succeeded);

        var firstAfterUp = await service.GetAsync(firstId, CancellationToken.None);
        var secondAfterUp = await service.GetAsync(secondId, CancellationToken.None);
        Assert.True(secondAfterUp!.DisplayOrder < firstAfterUp!.DisplayOrder);

        var downResult = await service.MoveDownAsync(secondId, CancellationToken.None);
        Assert.True(downResult.Succeeded);

        var firstAfterDown = await service.GetAsync(firstId, CancellationToken.None);
        var secondAfterDown = await service.GetAsync(secondId, CancellationToken.None);
        Assert.True(firstAfterDown!.DisplayOrder < secondAfterDown!.DisplayOrder);
    }

    [Fact]
    public async Task MoveUpAsync_AlreadyFirstSibling_ReturnsFailure()
    {
        var (firstId, _) = await SeedTwoSiblingsAsync();

        await using var db = TestDbContextFactory.Create();
        var service = new CategoryAdminService(db, new NoOpCacheInvalidator(), new NoOpAuditLog());

        var result = await service.MoveUpAsync(firstId, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    private static async Task<(int ParentId, int ChildId)> SeedParentAndChildAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var parent = new Category(Slug.Create("cat-parent-" + Guid.NewGuid().ToString("N")), "Родитель", 0);
        var child = new Category(Slug.Create("cat-child-" + Guid.NewGuid().ToString("N")), "Ребёнок", 0);
        child.SetParent(parent);

        setup.Categories.AddRange(parent, child);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (parent.Id, child.Id);
    }

    // Общий родитель, не корень: сиблинги на верхнем уровне делят его с фикстурами других
    // прогонов (тесты не чистят за собой строки, GUIDE.md) — их сравнительный DisplayOrder
    // не предсказуем. Свой родитель гарантирует, что группа братьев — ровно эти два.
    private static async Task<(int FirstId, int SecondId)> SeedTwoSiblingsAsync()
    {
        await using var setup = TestDbContextFactory.Create();

        var parent = new Category(Slug.Create("cat-sibling-parent-" + Guid.NewGuid().ToString("N")), "Родитель", 0);
        var first = new Category(Slug.Create("cat-sibling-a-" + Guid.NewGuid().ToString("N")), "Первый", 0);
        var second = new Category(Slug.Create("cat-sibling-b-" + Guid.NewGuid().ToString("N")), "Второй", 1);
        first.SetParent(parent);
        second.SetParent(parent);

        setup.Categories.AddRange(parent, first, second);
        await setup.SaveChangesAsync(CancellationToken.None);

        return (first.Id, second.Id);
    }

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
