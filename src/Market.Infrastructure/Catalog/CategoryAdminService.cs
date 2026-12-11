using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="ICategoryAdminService"/>
internal sealed class CategoryAdminService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : ICategoryAdminService
{
    public async Task<IReadOnlyList<CategoryAdminItem>> ListAsync(CancellationToken cancellationToken)
    {
        // AsNoTracking() не наполняет теневые свойства сущности — xmin читается отдельным полем
        // проекции, не через db.Entry(...), иначе получится значение по умолчанию, а не из строки.
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new { Category = c, RowVersion = EF.Property<uint>(c, "xmin") })
            .ToListAsync(cancellationToken);

        var counts = await db.Products.AsNoTracking()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);
        var sellerCounts = await SellerCountsAsync(null, cancellationToken);

        return categories
            .Select(x => new CategoryAdminItem(
                x.Category.Id, x.Category.Slug.Value, x.Category.Name, x.Category.DisplayOrder,
                x.Category.IsActive, counts.GetValueOrDefault(x.Category.Id), x.RowVersion, x.Category.ParentId,
                sellerCounts.GetValueOrDefault(x.Category.Id), x.Category.Seo.Title, x.Category.Seo.H1,
                x.Category.Seo.Description))
            .ToList();
    }

    public async Task<CategoryAdminItem?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var found = await db.Categories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new { Category = c, RowVersion = EF.Property<uint>(c, "xmin") })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var productCount = await db.Products.AsNoTracking().CountAsync(p => p.CategoryId == id, cancellationToken);
        var sellerCount = (await SellerCountsAsync(id, cancellationToken)).GetValueOrDefault(id);
        return new CategoryAdminItem(
            found.Category.Id, found.Category.Slug.Value, found.Category.Name, found.Category.DisplayOrder,
            found.Category.IsActive, productCount, found.RowVersion, found.Category.ParentId,
            sellerCount, found.Category.Seo.Title, found.Category.Seo.H1, found.Category.Seo.Description);
    }

    public async Task<CategoryOperationResult> UpdateSeoAsync(
        int id, SeoInput seo, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryOperationResult.Failure("Категория не найдена.");
        }

        db.Entry(category).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            category.SetSeo(SeoFields.Parse(seo.Title, seo.H1, seo.Description));
        }
        catch (ArgumentException ex)
        {
            return CategoryOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(category).State = EntityState.Detached;
            return CategoryOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateCategoryAsync(category.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CategorySeoUpdate", "Category", category.Id.ToString(),
                $"Категория «{category.Name}»: SEO-поля изменены"),
            cancellationToken);
        return CategoryOperationResult.Success();
    }

    // Число продавцов с активными товарами — тот же фильтр, что держит витрину (CatalogQueries):
    // формула title категории считает именно их, и предпросмотр консоли должен совпадать с витриной.
    private async Task<Dictionary<int, int>> SellerCountsAsync(int? categoryId, CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking()
            .Where(p => p.IsActive && !p.HiddenByOwner && p.Seller.State == SellerState.Active);
        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        return await query
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Sellers = g.Select(p => p.SellerId).Distinct().Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Sellers, cancellationToken);
    }

    public async Task<CategoryOperationResult> CreateAsync(
        string name, string slug, int displayOrder, int? parentId, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CategoryOperationResult.Failure("Название категории не может быть пустым.");
        }

        // Практическая транслитерация уже есть для продавцов — второй раз её не пишем.
        var slugValue = string.IsNullOrWhiteSpace(slug) ? SellerSlugGenerator.Slugify(name) : slug.Trim();
        if (slugValue.Length == 0)
        {
            return CategoryOperationResult.Failure("Не удалось выработать адрес из названия — укажите его вручную.");
        }

        if (!TryCreateSlug(slugValue, out var parsedSlug, out var slugError))
        {
            return CategoryOperationResult.Failure(slugError!);
        }

        if (await db.Categories.AsNoTracking().AnyAsync(c => c.Slug == parsedSlug, cancellationToken))
        {
            return CategoryOperationResult.Failure($"Адрес «{parsedSlug.Value}» уже занят другой категорией.");
        }

        Category? parent = null;
        if (parentId is not null)
        {
            parent = await db.Categories.FirstOrDefaultAsync(c => c.Id == parentId, cancellationToken);
            if (parent is null)
            {
                return CategoryOperationResult.Failure("Выбранный родитель не найден.");
            }
        }

        Category category;
        try
        {
            category = new Category(parsedSlug, name, displayOrder);
            category.SetParent(parent);
        }
        catch (ArgumentException ex)
        {
            return CategoryOperationResult.Failure(ex.Message);
        }

        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateCategoryAsync(category.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CategoryCreate", "Category", category.Id.ToString(),
                $"Категория «{category.Name}» создана"),
            cancellationToken);
        return CategoryOperationResult.CreatedResult(category.Id);
    }

    public async Task<CategoryOperationResult> UpdateAsync(
        int id, string name, string slug, int displayOrder, int? parentId, uint rowVersion,
        string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryOperationResult.Failure("Категория не найдена.");
        }

        // Значение xmin, снятое при открытии формы, становится «ожидаемым исходным» —
        // SaveChanges допишет его в WHERE и провалится, если строку успели изменить.
        db.Entry(category).Property<uint>("xmin").OriginalValue = rowVersion;

        // Сбрасываем адрес, под которым категория реально закэширована сейчас — не новый,
        // у которого пока нет кэша.
        var cachedSlug = category.Slug.Value;

        // Пустое значение (в т.ч. null — форма присылает null, не "", на очищенном поле) означает
        // «адрес не меняем», как и на создании: поле необязательное, required в разметке нет.
        var trimmedSlug = string.IsNullOrWhiteSpace(slug) ? string.Empty : slug.Trim();
        if (trimmedSlug.Length > 0 && trimmedSlug != category.Slug.Value)
        {
            if (!TryCreateSlug(trimmedSlug, out var newSlug, out var slugError))
            {
                return CategoryOperationResult.Failure(slugError!);
            }

            if (await db.Categories.AsNoTracking().AnyAsync(c => c.Id != id && c.Slug == newSlug, cancellationToken))
            {
                return CategoryOperationResult.Failure($"Адрес «{newSlug.Value}» уже занят другой категорией.");
            }

            category.ChangeSlug(newSlug);
        }

        Category? parent = null;
        if (parentId is not null)
        {
            // Прямой цикл (родитель — сама категория) ловит и домен (SetParent), но здесь нужен
            // цикл по всей цепочке предков — категория не может переехать в собственное поддерево,
            // не только не может стать сама себе прямым родителем.
            if (await WouldCreateCycleAsync(id, parentId.Value, cancellationToken))
            {
                return CategoryOperationResult.Failure(
                    "Категория не может стать потомком своего же поддерева.");
            }

            parent = await db.Categories.FirstOrDefaultAsync(c => c.Id == parentId, cancellationToken);
            if (parent is null)
            {
                return CategoryOperationResult.Failure("Выбранный родитель не найден.");
            }
        }

        try
        {
            category.UpdateDetails(name, displayOrder);
            category.SetParent(parent);
        }
        catch (ArgumentException ex)
        {
            return CategoryOperationResult.Failure(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return CategoryOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(category).State = EntityState.Detached;
            return CategoryOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateCategoryAsync(cachedSlug, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "CategoryUpdate", "Category", category.Id.ToString(),
                $"Категория «{category.Name}» изменена"),
            cancellationToken);
        return CategoryOperationResult.Success();
    }

    public Task<CategoryOperationResult> MoveUpAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: -1, cancellationToken);

    public Task<CategoryOperationResult> MoveDownAsync(int id, CancellationToken cancellationToken) =>
        SwapWithSiblingAsync(id, direction: 1, cancellationToken);

    private async Task<CategoryOperationResult> SwapWithSiblingAsync(
        int id, int direction, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryOperationResult.Failure("Категория не найдена.");
        }

        var siblings = await db.Categories
            .Where(c => c.ParentId == category.ParentId)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        var index = siblings.FindIndex(c => c.Id == id);
        var swapWithIndex = index + direction;
        if (swapWithIndex < 0 || swapWithIndex >= siblings.Count)
        {
            return CategoryOperationResult.Failure("Категория уже на краю списка среди своих.");
        }

        var swapWith = siblings[swapWithIndex];
        var currentOrder = category.DisplayOrder;
        category.SetDisplayOrder(swapWith.DisplayOrder);
        swapWith.SetDisplayOrder(currentOrder);

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateCategoryAsync(category.Slug.Value, cancellationToken);
        await cacheInvalidator.InvalidateCategoryAsync(swapWith.Slug.Value, cancellationToken);
        return CategoryOperationResult.Success();
    }

    /// <summary>
    /// Поднимается по цепочке предков от <paramref name="proposedParentId"/> — <c>true</c>,
    /// если на пути встретилась сама категория <paramref name="categoryId"/> (прямой цикл или
    /// перенос в собственное поддерево).
    /// </summary>
    private async Task<bool> WouldCreateCycleAsync(
        int categoryId, int proposedParentId, CancellationToken cancellationToken)
    {
        int? currentId = proposedParentId;
        var guard = 0;
        while (currentId is not null)
        {
            if (currentId == categoryId)
            {
                return true;
            }

            // Число категорий на площадке — десятки, не тысячи; более длинная цепочка предков
            // означает испорченные данные, не настоящее дерево — не зацикливаемся на них.
            if (++guard > 1000)
            {
                return true;
            }

            currentId = await db.Categories.AsNoTracking()
                .Where(c => c.Id == currentId)
                .Select(c => c.ParentId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return false;
    }

    public Task<CategoryOperationResult> DeactivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(id, active: false, actingUserId, actingUserName, cancellationToken);

    public Task<CategoryOperationResult> ActivateAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        SetActiveAsync(id, active: true, actingUserId, actingUserName, cancellationToken);

    public async Task<CategoryOperationResult> DeleteAsync(
        int id, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryOperationResult.Failure("Категория не найдена.");
        }

        var hasProducts = await db.Products.AsNoTracking().AnyAsync(p => p.CategoryId == id, cancellationToken);
        if (hasProducts)
        {
            return CategoryOperationResult.Failure(
                "Нельзя удалить категорию, в которой есть товары — деактивируйте её вместо удаления.");
        }

        var deletedSlug = category.Slug.Value;
        var deletedName = category.Name;
        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateCategoryAsync(deletedSlug, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "CategoryDelete", "Category", id.ToString(), $"Категория «{deletedName}» удалена"),
            cancellationToken);
        return CategoryOperationResult.Success();
    }

    private async Task<CategoryOperationResult> SetActiveAsync(
        int id, bool active, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return CategoryOperationResult.Failure("Категория не найдена.");
        }

        if (active)
        {
            category.Activate();
        }
        else
        {
            category.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateCategoryAsync(category.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, active ? "CategoryActivate" : "CategoryDeactivate", "Category",
                id.ToString(), $"Категория «{category.Name}» {(active ? "возвращена в навигацию" : "скрыта из навигации")}"),
            cancellationToken);
        return CategoryOperationResult.Success();
    }

    private static bool TryCreateSlug(string value, out Slug slug, out string? error)
    {
        try
        {
            slug = Slug.Create(value);
            error = null;
            return true;
        }
        catch (ArgumentException ex)
        {
            slug = null!;
            error = ex.Message;
            return false;
        }
    }
}
