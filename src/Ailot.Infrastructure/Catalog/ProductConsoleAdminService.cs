using Ailot.Application;
using Ailot.Domain;
using Ailot.Infrastructure.Identity;
using Ailot.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ailot.Infrastructure.Catalog;

/// <inheritdoc cref="IProductConsoleAdminService"/>
internal sealed class ProductConsoleAdminService(
    AilotDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog, ImageProcessor imageProcessor)
    : IProductConsoleAdminService
{
    public async Task<ProductConsoleAdminPage> ListAsync(
        ProductConsoleAdminFilter filter, string sort, string direction, int pageNumber, int pageSize,
        CancellationToken cancellationToken)
    {
        var filtered = ApplyFilter(db.Products.AsNoTracking(), filter);
        var totalCount = await filtered.CountAsync(cancellationToken);

        // Where→Join→OrderBy→Select→Skip→Take анонимными типами до материализующего Select —
        // иначе EF не транслирует сортировку поверх подзапроса (тот же приём, что в
        // ProductConsoleService/OrderConsoleService).
        var joined =
            from p in filtered
            join s in db.Sellers.AsNoTracking() on p.SellerId equals s.Id
            join c in db.Categories.AsNoTracking() on p.CategoryId equals c.Id
            select new { Product = p, SellerName = s.Name, CategoryName = c.Name };

        var descending = direction == "desc";
        var ordered = sort switch
        {
            "seller" => descending
                ? joined.OrderByDescending(x => x.SellerName)
                : joined.OrderBy(x => x.SellerName),
            "category" => descending
                ? joined.OrderByDescending(x => x.CategoryName)
                : joined.OrderBy(x => x.CategoryName),
            "price" => descending
                ? joined.OrderByDescending(x => x.Product.PriceKopecks)
                : joined.OrderBy(x => x.Product.PriceKopecks),
            "orders" => descending
                ? joined.OrderByDescending(x => db.OrderLines.Count(l => l.ProductId == x.Product.Id))
                : joined.OrderBy(x => db.OrderLines.Count(l => l.ProductId == x.Product.Id)),
            "revenue" => descending
                ? joined.OrderByDescending(x => db.OrderLines
                    .Where(l => l.ProductId == x.Product.Id)
                    .Sum(l => (long?)l.TotalKopecks) ?? 0)
                : joined.OrderBy(x => db.OrderLines
                    .Where(l => l.ProductId == x.Product.Id)
                    .Sum(l => (long?)l.TotalKopecks) ?? 0),
            _ => descending
                ? joined.OrderByDescending(x => x.Product.Name)
                : joined.OrderBy(x => x.Product.Name),
        };

        var page = Math.Max(pageNumber, 1);
        var rows = await ordered
            .Select(x => new
            {
                x.Product.Id,
                x.Product.Name,
                x.Product.Sku,
                x.Product.SellerId,
                x.SellerName,
                x.CategoryName,
                x.Product.PriceKopecks,
                x.Product.IsActive,
                x.Product.HiddenByOwner,
                x.Product.VerifiedByOwner,
                x.Product.Availability,
                x.Product.LeadTimeDays,
            })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Показатели считаются по строкам заявок только для показанной страницы — на весь
        // каталог это была бы тяжёлая агрегация, а консоли она нужна лишь в строках списка.
        var ids = rows.Select(r => (int?)r.Id).ToList();
        var lineRows = await db.OrderLines.AsNoTracking()
            .Where(l => ids.Contains(l.ProductId))
            .Select(l => new { ProductId = l.ProductId, l.OrderId, l.TotalKopecks })
            .ToListAsync(cancellationToken);
        var metrics = lineRows
            .Where(l => l.ProductId is not null)
            .GroupBy(l => l.ProductId!.Value)
            .ToDictionary(
                g => g.Key,
                g => (OrderCount: g.Select(x => x.OrderId).Distinct().Count(), Revenue: g.Sum(x => x.TotalKopecks)));

        var items = rows
            .Select(r =>
            {
                var (orderCount, revenue) = metrics.GetValueOrDefault(r.Id);
                return new ProductConsoleAdminRow(
                    r.Id, r.Name, r.Sku, r.SellerName, r.SellerId, r.CategoryName, r.PriceKopecks,
                    r.IsActive, r.HiddenByOwner, r.VerifiedByOwner,
                    orderCount, revenue, r.Availability, r.LeadTimeDays);
            })
            .ToList();

        return new ProductConsoleAdminPage(items, totalCount);
    }

    public async Task<ProductConsoleAdminDetails?> GetAsync(int productId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Seller)
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var variants = product.Variants
            .OrderBy(v => v.Code)
            .Select(v => new ProductConsoleAdminVariant(v.Code, v.Name, v.PriceKopecks, v.StockQuantity))
            .ToList();
        var images = product.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => new ProductConsoleAdminImage(i.FilePath, i.Width, i.Height, i.DisplayOrder))
            .ToList();

        var orderRows = await (
            from line in db.OrderLines.AsNoTracking()
            join order in db.Orders.AsNoTracking() on line.OrderId equals order.Id
            where line.ProductId == productId
            orderby order.CreatedAtUtc descending
            select new ProductConsoleAdminOrderRow(
                order.Id, order.Number, order.CreatedAtUtc, order.Contact.Name, order.TotalKopecks,
                order.Status, line.Quantity))
            .Take(20)
            .ToListAsync(cancellationToken);

        var lineTotals = await db.OrderLines.AsNoTracking()
            .Where(l => l.ProductId == productId)
            .Select(l => new { l.OrderId, l.TotalKopecks })
            .ToListAsync(cancellationToken);
        var orderCount = lineTotals.Select(l => l.OrderId).Distinct().Count();
        var revenue = lineTotals.Sum(l => l.TotalKopecks);

        var reviewCount = await db.Reviews.AsNoTracking().CountAsync(r => r.ProductId == productId, cancellationToken);
        var questionCount = await db.ProductQuestions.AsNoTracking()
            .CountAsync(q => q.ProductId == productId, cancellationToken);

        return new ProductConsoleAdminDetails(
            product.Id, product.Slug.Value, product.Name, product.Sku, product.ShortDescription,
            product.DescriptionHtml, product.PriceKopecks, product.StockQuantity, product.Availability,
            product.LeadTimeDays, product.IsActive, product.HiddenByOwner, product.HiddenReason,
            product.VerifiedByOwner, product.Manufacturer, product.Industry, product.Stack, product.Maturity,
            product.Limitations, product.SellerId, product.Seller.Name, product.Seller.Slug.Value,
            product.CategoryId, product.Category.Name, product.Images.Count, variants, images, orderRows,
            revenue, orderCount, reviewCount, questionCount);
    }

    public async Task<ProductConsoleAdminEdit?> GetForEditAsync(int productId, CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new ProductConsoleAdminEdit(
                p.Id, p.Slug.Value, p.SellerId, p.CategoryId, p.Name, p.Sku, p.ShortDescription,
                p.DescriptionHtml, p.PriceKopecks, p.StockQuantity, p.IsActive, p.HiddenByOwner, p.HiddenReason,
                p.VerifiedByOwner, p.Manufacturer, p.Availability, p.LeadTimeDays,
                p.Industry, p.Stack, p.Maturity, p.Limitations, EF.Property<uint>(p, "xmin")))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ProductConsoleAdminResult> CreateAsync(
        ProductConsoleAdminInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            return ProductConsoleAdminResult.Failure("Название решения не может быть пустым.");
        }

        var seller = await db.Sellers.FirstOrDefaultAsync(
            s => s.Id == input.SellerId && s.State == SellerState.Active, cancellationToken);
        if (seller is null)
        {
            return ProductConsoleAdminResult.Failure("Выберите активного разработчика — у него будет карточка решения.");
        }

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == input.CategoryId, cancellationToken);
        if (category is null)
        {
            return ProductConsoleAdminResult.Failure("Выберите категорию из списка.");
        }

        var slugValue = string.IsNullOrWhiteSpace(input.Slug) ? SellerSlugGenerator.Slugify(input.Name) : input.Slug.Trim();
        if (slugValue.Length == 0)
        {
            return ProductConsoleAdminResult.Failure("Не удалось выработать адрес из названия — укажите его вручную.");
        }

        if (!TryCreateSlug(slugValue, out var slug, out var slugError))
        {
            return ProductConsoleAdminResult.Failure(slugError!);
        }

        if (await db.Products.AsNoTracking().AnyAsync(p => p.Slug == slug, cancellationToken))
        {
            return ProductConsoleAdminResult.Failure($"Адрес «{slug.Value}» уже занят другим решением.");
        }

        Product product;
        try
        {
            product = new Product(
                slug, seller, category, input.Name, input.Sku ?? string.Empty, input.ShortDescription ?? string.Empty,
                HtmlSanitizer.Sanitize(input.DescriptionHtml), input.PriceKopecks, input.StockQuantity);
            product.SetAvailability(input.Availability, input.LeadTimeDays);
            product.SetManufacturer(input.Manufacturer ?? string.Empty);
            product.SetRegistryAttributes(input.Industry, input.Stack, input.Maturity, input.Limitations);
            if (!input.IsActive)
            {
                product.Deactivate();
            }
        }
        catch (ArgumentException ex)
        {
            return ProductConsoleAdminResult.Failure(ExMessage(ex));
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [category.Slug.Value], seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductCreate", "Product", product.Id.ToString(),
                $"Решение «{product.Name}» создано, разработчик «{seller.Name}»"),
            cancellationToken);
        return ProductConsoleAdminResult.SuccessResult(product.Id);
    }

    public async Task<ProductConsoleAdminResult> UpdateAsync(
        int productId, ProductConsoleAdminInput input, uint rowVersion, string actingUserId, string actingUserName,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleAdminResult.NotFound();
        }

        db.Entry(product).Property<uint>("xmin").OriginalValue = rowVersion;

        var cachedProductSlug = product.Slug.Value;
        var cachedCategorySlug = product.Category.Slug.Value;
        var cachedSellerSlug = product.Seller.Slug.Value;

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == input.CategoryId, cancellationToken);
        if (category is null)
        {
            return ProductConsoleAdminResult.Failure("Выберите категорию из списка.");
        }

        // Перенос к другому разработчику — действие консоли владельца. В домене у товара нет
        // метода смены владельца (в кабинете это запрещено), поэтому навигация меняется здесь,
        // на уровне сервиса, и оба профиля сбрасываются из кэша витрины.
        var sellerChanged = input.SellerId != product.SellerId;
        Seller? newSeller = null;
        if (sellerChanged)
        {
            newSeller = await db.Sellers.FirstOrDefaultAsync(
                s => s.Id == input.SellerId && s.State == SellerState.Active, cancellationToken);
            if (newSeller is null)
            {
                return ProductConsoleAdminResult.Failure("Выберите активного разработчика — он станет владельцем решения.");
            }
        }

        var trimmedSlug = (input.Slug ?? string.Empty).Trim();
        if (trimmedSlug.Length > 0 && trimmedSlug != product.Slug.Value)
        {
            if (!TryCreateSlug(trimmedSlug, out var newSlug, out var slugError))
            {
                return ProductConsoleAdminResult.Failure(slugError!);
            }

            if (await db.Products.AsNoTracking().AnyAsync(p => p.Id != productId && p.Slug == newSlug, cancellationToken))
            {
                return ProductConsoleAdminResult.Failure($"Адрес «{newSlug.Value}» уже занят другим решением.");
            }

            product.ChangeSlug(newSlug);
        }

        try
        {
            product.UpdateDetails(
                category, input.Name, input.Sku ?? string.Empty, input.ShortDescription ?? string.Empty,
                HtmlSanitizer.Sanitize(input.DescriptionHtml), input.PriceKopecks, input.StockQuantity);
            product.SetAvailability(input.Availability, input.LeadTimeDays);
            product.SetManufacturer(input.Manufacturer ?? string.Empty);
            product.SetRegistryAttributes(input.Industry, input.Stack, input.Maturity, input.Limitations);
        }
        catch (ArgumentException ex)
        {
            return ProductConsoleAdminResult.Failure(ExMessage(ex));
        }

        if (input.IsActive)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        if (newSeller is not null)
        {
            db.Entry(product).Reference(p => p.Seller).CurrentValue = newSeller;
        }

        var categorySlugs = category.Slug.Value == cachedCategorySlug
            ? new[] { cachedCategorySlug }
            : new[] { cachedCategorySlug, category.Slug.Value };

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(product).State = EntityState.Detached;
            return ProductConsoleAdminResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateProductAsync(cachedProductSlug, categorySlugs, cachedSellerSlug, cancellationToken);
        if (newSeller is not null)
        {
            await cacheInvalidator.InvalidateSellerProfileAsync(newSeller.Slug.Value, cancellationToken);
        }

        var transferNote = newSeller is null ? string.Empty : $", владелец сменён на «{newSeller.Name}»";
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductUpdate", "Product", product.Id.ToString(),
                $"Решение «{product.Name}» изменено{transferNote}"),
            cancellationToken);
        return ProductConsoleAdminResult.SuccessResult(product.Id);
    }

    public async Task<ProductConsoleAdminResult> DeleteAsync(
        int productId, string imagesRoot, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleAdminResult.NotFound();
        }

        // Строки заявок хранят снимок, но ссылаются на живое решение: удаление стёрло бы связь
        // истории с каталогом. Такое решение снимают с витрины, а не удаляют.
        var orderCount = await db.OrderLines.AsNoTracking()
            .Where(l => l.ProductId == productId)
            .Select(l => l.OrderId)
            .Distinct()
            .CountAsync(cancellationToken);
        if (orderCount > 0)
        {
            return ProductConsoleAdminResult.Failure(
                $"Удалить нельзя: решение фигурирует в заявках ({orderCount}). "
                + "Снимите его с витрины — история заявок сохранится.");
        }

        var (deletedSlug, categorySlug, sellerSlug) =
            (product.Slug.Value, product.Category.Slug.Value, product.Seller.Slug.Value);
        var deletedName = product.Name;
        var imagePaths = product.Images.Select(i => i.FilePath).ToList();

        db.Products.Remove(product);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(product).State = EntityState.Detached;
            return ProductConsoleAdminResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        foreach (var imagePath in imagePaths)
        {
            imageProcessor.DeleteFiles(imagesRoot, imagePath);
        }

        await cacheInvalidator.InvalidateProductAsync(deletedSlug, [categorySlug], sellerSlug, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, "ProductDelete", "Product", productId.ToString(),
                $"Решение «{deletedName}» удалено"),
            cancellationToken);
        return ProductConsoleAdminResult.SuccessResult(productId);
    }

    public Task<ProductConsoleAdminResult> HideAsync(
        int productId, string reason, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyModerationAsync(
            productId, product => product.HideByOwner(reason), cancellationToken,
            "ProductHide", product => $"Решение «{product.Name}» скрыто с витрины — причина: {reason}",
            actingUserId, actingUserName);

    public Task<ProductConsoleAdminResult> UnhideAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyModerationAsync(
            productId, product => product.UnhideByOwner(), cancellationToken,
            "ProductUnhide", product => $"Решение «{product.Name}» возвращено на витрину",
            actingUserId, actingUserName);

    public Task<ProductConsoleAdminResult> VerifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyModerationAsync(
            productId, product => product.VerifyByOwner(), cancellationToken,
            "ProductVerify", product => $"Решение «{product.Name}» отмечено «Проверено площадкой»",
            actingUserId, actingUserName);

    public Task<ProductConsoleAdminResult> UnverifyAsync(
        int productId, string actingUserId, string actingUserName, CancellationToken cancellationToken) =>
        ApplyModerationAsync(
            productId, product => product.UnverifyByOwner(), cancellationToken,
            "ProductUnverify", product => $"Решение «{product.Name}»: отметка «Проверено площадкой» снята",
            actingUserId, actingUserName);

    /// <summary>
    /// Общий путь модерации: переход домена, сохранение, сброс кэша витрины и строка журнала.
    /// Причина скрытия в журнал не попадает (она уходит продавцу в письмо кабинета) — только факт
    /// в описании, которое строится лямбдой от самого решения.
    /// </summary>
    private async Task<ProductConsoleAdminResult> ApplyModerationAsync(
        int productId, Action<Product> transition, CancellationToken cancellationToken,
        string auditAction, Func<Product, string> describe, string actingUserId, string actingUserName)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product is null)
        {
            return ProductConsoleAdminResult.NotFound();
        }

        try
        {
            transition(product);
        }
        catch (ArgumentException ex)
        {
            return ProductConsoleAdminResult.Failure(ExMessage(ex));
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(product).State = EntityState.Detached;
            return ProductConsoleAdminResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(
                actingUserId, actingUserName, auditAction, "Product", product.Id.ToString(),
                describe(product)),
            cancellationToken);
        return ProductConsoleAdminResult.SuccessResult(product.Id);
    }

    private static IQueryable<Product> ApplyFilter(IQueryable<Product> query, ProductConsoleAdminFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = "%" + EscapeLike(filter.Search.Trim()) + "%";
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern, @"\") || EF.Functions.ILike(p.Sku, pattern, @"\"));
        }

        if (filter.SellerId is { } sellerId)
        {
            query = query.Where(p => p.SellerId == sellerId);
        }

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        if (filter.Published is { } published)
        {
            query = query.Where(p => p.IsActive == published);
        }

        if (filter.HiddenByOwner is { } hiddenByOwner)
        {
            query = query.Where(p => p.HiddenByOwner == hiddenByOwner);
        }

        if (filter.Verified is { } verified)
        {
            query = query.Where(p => p.VerifiedByOwner == verified);
        }

        return query;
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

    /// <summary>
    /// Текст для человека: <see cref="ArgumentException.Message"/> несёт приписку
    /// « (Parameter 'имя')», которой в сообщении консоли не место (тот же приём, что
    /// CustomerConsoleService).
    /// </summary>
    private static string ExMessage(Exception ex)
    {
        if (ex is ArgumentException { ParamName: { } paramName }
            && ex.Message.EndsWith($" (Parameter '{paramName}')", StringComparison.Ordinal))
        {
            return ex.Message[..^$" (Parameter '{paramName}')".Length];
        }

        return ex.Message;
    }

    // Та же копия, что ProductConsoleService/ProductAdminService — свой запросный модуль, не общий метод.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
