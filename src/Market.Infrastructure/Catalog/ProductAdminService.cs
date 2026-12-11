using Market.Application;
using Market.Domain;
using Market.Infrastructure.Identity;
using Market.Infrastructure.Persistence;
using Market.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="IProductAdminService"/>
internal sealed class ProductAdminService(
    MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, ImageProcessor imageProcessor, IAuditLog auditLog)
    : IProductAdminService
{
    public async Task<Paged<ProductAdminItem>> ListAsync(
        string sellerUserId, string? search, int page, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return new Paged<ProductAdminItem>([], 1, 1);
        }

        var query = db.Products.AsNoTracking().Where(p => p.SellerId == sellerId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + EscapeLike(search.Trim()) + "%";
            query = query.Where(p => EF.Functions.ILike(p.Name, pattern, @"\") || EF.Functions.ILike(p.Sku, pattern, @"\"));
        }

        var itemsQuery = query
            .OrderBy(p => p.Name)
            .Select(p => new ProductAdminItem(
                p.Id, p.Name, p.Sku, p.PriceKopecks, p.StockQuantity, p.IsActive, p.Images.Count,
                p.HiddenByOwner, p.Availability, p.LeadTimeDays));

        return await Paging.ToPagedAsync(itemsQuery, page, cancellationToken);
    }

    public async Task<ProductEditItem?> GetAsync(string sellerUserId, int productId, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return null;
        }

        return await db.Products.AsNoTracking()
            .Where(p => p.Id == productId && p.SellerId == sellerId)
            .Select(p => new ProductEditItem(
                p.Id, p.Slug.Value, p.CategoryId, p.Name, p.Sku, p.ShortDescription, p.DescriptionHtml,
                p.PriceKopecks, p.StockQuantity, p.IsActive, EF.Property<uint>(p, "xmin"),
                p.HiddenByOwner, p.HiddenReason, p.Seller.Name, p.Seo.Title, p.Seo.H1, p.Seo.Description,
                p.Availability, p.LeadTimeDays, p.Manufacturer))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ProductOperationResult> UpdateSeoAsync(
        string sellerUserId, int productId, SeoInput seo, uint rowVersion, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return ProductOperationResult.NotFound();
        }

        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
        if (product is null)
        {
            return ProductOperationResult.NotFound();
        }

        db.Entry(product).Property<uint>("xmin").OriginalValue = rowVersion;

        try
        {
            product.SetSeo(SeoFields.Parse(seo.Title, seo.H1, seo.Description));
        }
        catch (ArgumentException ex)
        {
            return ProductOperationResult.Failure(ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(product).State = EntityState.Detached;
            return ProductOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [product.Category.Slug.Value], product.Seller.Slug.Value, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, product.Seller.Name, "ProductSeoUpdate", "Product", product.Id.ToString(), $"Товар «{product.Name}»: SEO-поля изменены"),
            cancellationToken);
        return ProductOperationResult.Success(product.Id);
    }

    public async Task<IReadOnlyList<CategoryOption>> ListCategoryOptionsAsync(CancellationToken cancellationToken) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new CategoryOption(c.Id, c.Name))
            .ToListAsync(cancellationToken);

    public async Task<ProductOperationResult> CreateAsync(
        string sellerUserId, ProductInput input, CancellationToken cancellationToken)
    {
        var seller = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == sellerUserId, cancellationToken);
        if (seller is null)
        {
            return ProductOperationResult.NotFound();
        }

        if (string.IsNullOrWhiteSpace(input.Name))
        {
            return ProductOperationResult.Failure("Название товара не может быть пустым.");
        }

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == input.CategoryId, cancellationToken);
        if (category is null)
        {
            return ProductOperationResult.Failure("Выберите категорию из списка.");
        }

        var slugValue = string.IsNullOrWhiteSpace(input.Slug) ? SellerSlugGenerator.Slugify(input.Name) : input.Slug.Trim();
        if (slugValue.Length == 0)
        {
            return ProductOperationResult.Failure("Не удалось выработать адрес из названия — укажите его вручную.");
        }

        if (!TryCreateSlug(slugValue, out var parsedSlug, out var slugError))
        {
            return ProductOperationResult.Failure(slugError!);
        }

        if (await db.Products.AsNoTracking().AnyAsync(p => p.Slug == parsedSlug, cancellationToken))
        {
            return ProductOperationResult.Failure($"Адрес «{parsedSlug.Value}» уже занят другим товаром.");
        }

        var descriptionHtml = HtmlSanitizer.Sanitize(input.DescriptionHtml);

        Product product;
        try
        {
            product = new Product(
                parsedSlug, seller, category, input.Name, input.Sku, input.ShortDescription, descriptionHtml,
                input.PriceKopecks, input.StockQuantity);
            product.SetAvailability(input.Availability, input.LeadTimeDays);
            product.SetManufacturer(input.Manufacturer);
        }
        catch (ArgumentException ex)
        {
            return ProductOperationResult.Failure(ex.Message);
        }

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        await cacheInvalidator.InvalidateProductAsync(
            product.Slug.Value, [category.Slug.Value], seller.Slug.Value, cancellationToken);
        // Имя в аудите — название магазина продавца, не человеческое имя учётной записи: так
        // продавец узнаваем в общем журнале консоли, где действия сотрудников подписаны иначе.
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, seller.Name, "ProductCreate", "Product", product.Id.ToString(), $"Товар «{product.Name}» создан"),
            cancellationToken);
        return ProductOperationResult.Success(product.Id);
    }

    public async Task<ProductOperationResult> UpdateAsync(
        string sellerUserId, int productId, ProductInput input, uint rowVersion, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return ProductOperationResult.NotFound();
        }

        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
        if (product is null)
        {
            return ProductOperationResult.NotFound();
        }

        // Значение xmin, снятое при открытии формы, становится «ожидаемым исходным» —
        // SaveChanges допишет его в WHERE и провалится, если строку успели изменить.
        db.Entry(product).Property<uint>("xmin").OriginalValue = rowVersion;

        // Сбрасываем адрес товара и категорию, под которыми он реально закэширован сейчас — не
        // новые, у которых пока нет кэша.
        var cachedProductSlug = product.Slug.Value;
        var cachedCategorySlug = product.Category.Slug.Value;
        var sellerSlug = product.Seller.Slug.Value;

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == input.CategoryId, cancellationToken);
        if (category is null)
        {
            return ProductOperationResult.Failure("Выберите категорию из списка.");
        }

        var trimmedSlug = input.Slug.Trim();
        if (trimmedSlug.Length > 0 && trimmedSlug != product.Slug.Value)
        {
            if (!TryCreateSlug(trimmedSlug, out var newSlug, out var slugError))
            {
                return ProductOperationResult.Failure(slugError!);
            }

            if (await db.Products.AsNoTracking().AnyAsync(p => p.Id != productId && p.Slug == newSlug, cancellationToken))
            {
                return ProductOperationResult.Failure($"Адрес «{newSlug.Value}» уже занят другим товаром.");
            }

            product.ChangeSlug(newSlug);
        }

        try
        {
            product.UpdateDetails(
                category, input.Name, input.Sku, input.ShortDescription,
                HtmlSanitizer.Sanitize(input.DescriptionHtml), input.PriceKopecks, input.StockQuantity);
            product.SetAvailability(input.Availability, input.LeadTimeDays);
            product.SetManufacturer(input.Manufacturer);
        }
        catch (ArgumentException ex)
        {
            return ProductOperationResult.Failure(ex.Message);
        }

        if (input.IsActive)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        // Категория могла смениться этим же сохранением — сбрасываем и старую (товар из неё
        // пропал), и новую (товар в ней появился), когда они разные.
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
            return ProductOperationResult.ConflictResult();
        }

        await cacheInvalidator.InvalidateProductAsync(cachedProductSlug, categorySlugs, sellerSlug, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, product.Seller.Name, "ProductUpdate", "Product", product.Id.ToString(), $"Товар «{product.Name}» изменён"),
            cancellationToken);
        return ProductOperationResult.Success(product.Id);
    }

    public async Task<ProductOperationResult> DeleteAsync(
        string sellerUserId, int productId, string imagesRoot, CancellationToken cancellationToken)
    {
        var sellerId = await ResolveSellerIdAsync(sellerUserId, cancellationToken);
        if (sellerId is null)
        {
            return ProductOperationResult.NotFound();
        }

        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Seller)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId, cancellationToken);
        if (product is null)
        {
            return ProductOperationResult.NotFound();
        }

        var (deletedSlug, categorySlug, sellerSlug) =
            (product.Slug.Value, product.Category.Slug.Value, product.Seller.Slug.Value);
        var (deletedName, sellerName) = (product.Name, product.Seller.Name);
        var imagePaths = product.Images.Select(i => i.FilePath).ToList();
        db.Products.Remove(product);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Соседняя вкладка уже изменила или удалила этот же товар между открытием списка
            // и нажатием «Удалить» — у кнопки нет токена формы, поэтому конфликт неотличим от
            // «уже удалён»; список ниже перечитывается сам собой при возврате на страницу.
            db.Entry(product).State = EntityState.Detached;
            return ProductOperationResult.Failure("Запись изменена или удалена, откройте её заново.");
        }

        foreach (var imagePath in imagePaths)
        {
            imageProcessor.DeleteFiles(imagesRoot, imagePath);
        }

        await cacheInvalidator.InvalidateProductAsync(deletedSlug, [categorySlug], sellerSlug, cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(sellerUserId, sellerName, "ProductDelete", "Product", productId.ToString(), $"Товар «{deletedName}» удалён"),
            cancellationToken);
        return ProductOperationResult.Success(productId);
    }

    private async Task<int?> ResolveSellerIdAsync(string sellerUserId, CancellationToken cancellationToken) =>
        await db.Sellers.AsNoTracking()
            .Where(s => s.UserId == sellerUserId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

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

    // Тот же приём, что ICatalogQueries.SearchAsync (Market.Infrastructure/Queries/CatalogQueries.cs) —
    // отдельная копия, не общий метод: изменение общего запросного модуля не входит в задачу кабинета
    // продавца. Экранирование обязательно — иначе `%`/`_` в поисковой строке продавца работали бы
    // как подстановочные символы LIKE, а не буквальный текст.
    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
