using Market.Domain;
using Market.Infrastructure.Catalog;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Import;

/// <summary>
/// Прогон импорта: sitemap → карточки → продавцы/категории/товары/варианты/фото в БД.
/// Один плохой товар не останавливает прогон — пропускается с причиной в отчёте.
/// </summary>
internal sealed class CatalogImporter(
    MarketDbContext db, SourceClient source, ImageProcessor imageProcessor, ImportOptions importOptions,
    ImportManifest manifest)
{
    /// <summary>
    /// Часть каталога источника отдаёт товар с пустой категорией (проверено на живых данных —
    /// не единичный случай). Схема требует категорию у каждого товара; вместо отказа от импорта
    /// таких товаров они уходят в одну служебную категорию — обычное решение, не изменение схемы.
    /// </summary>
    private const string UncategorizedSlug = "bez-kategorii";
    private const string UncategorizedName = "Без категории";

    private int _nextCategoryDisplayOrder;
    private Category? _uncategorized;

    /// <summary>Продавцы, по которым предупреждение манифеста уже выдано — один раз, не на каждый товар.</summary>
    private readonly HashSet<string> _warnedSellers = new(StringComparer.OrdinalIgnoreCase);

    public async Task<ImportReport> RunAsync(CancellationToken ct)
    {
        var report = new ImportReport();
        _nextCategoryDisplayOrder = await db.Categories.CountAsync(ct);

        // Манифест ограничивает прогон своим списком: sitemap не читается, а товары, которых
        // в списке нет, не считаются «пропавшими из источника» и не деактивируются.
        var slugs = manifest.IsRestricted
            ? manifest.Products.Select(p => p.Slug).ToList()
            : await source.FetchProductSlugsAsync(ct);
        report.SourceSlugCount = slugs.Count;

        var seenSlugs = new HashSet<string>();

        for (var i = 0; i < slugs.Count; i++)
        {
            var slug = slugs[i];
            if ((i + 1) % 50 == 0)
            {
                Console.WriteLine($"  {i + 1}/{slugs.Count}...");
            }

            var raw = await source.FetchProductAsync(slug, ct);
            if (raw is null)
            {
                report.SkippedProducts.Add((slug, "карточка не получена или не разобрана"));
                continue;
            }

            if (string.IsNullOrWhiteSpace(raw.Shop?.Slug))
            {
                report.SkippedProducts.Add((slug, "в карточке нет продавца"));
                continue;
            }

            try
            {
                var seller = await UpsertSellerAsync(raw.Shop, report, ct);
                var categoryOverride = manifest.FindProduct(slug)?.Category;
                var category = !string.IsNullOrWhiteSpace(categoryOverride)
                    ? await ResolveManifestCategoryAsync(categoryOverride, report, ct)
                    : string.IsNullOrWhiteSpace(raw.Category?.Slug)
                        ? await GetOrCreateUncategorizedAsync(report, ct)
                        : await UpsertCategoryAsync(raw.Category, report, ct);
                await UpsertProductAsync(slug, raw, seller, category, report, ct);
                seenSlugs.Add(slug);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                report.SkippedProducts.Add((slug, ex.Message));
            }
        }

        if (!manifest.IsRestricted)
        {
            report.ProductsDeactivated = await DeactivateMissingProductsAsync(seenSlugs, ct);
        }

        return report;
    }

    private async Task<Seller> UpsertSellerAsync(SourceShop shop, ImportReport report, CancellationToken ct)
    {
        var slug = Slug.Create(shop.Slug.ToLowerInvariant());
        manifest.Sellers.TryGetValue(shop.Slug, out var rule);
        var name = string.IsNullOrWhiteSpace(rule?.Name) ? shop.Title : rule.Name;

        var existing = await db.Sellers.FirstOrDefaultAsync(s => s.Slug == slug, ct);
        Seller seller;
        if (existing is not null)
        {
            var description = string.IsNullOrWhiteSpace(rule?.Description) ? existing.Description : rule.Description;
            existing.UpdateProfile(name, description, existing.PaymentTerms, existing.DeliveryTerms);
            report.SellersUpdated++;
            seller = existing;
        }
        else
        {
            seller = new Seller(slug, name, rule?.Description ?? string.Empty, string.Empty, string.Empty);
            db.Sellers.Add(seller);
            report.SellersCreated++;
        }

        await AttachAccountAsync(seller, rule, report, ct);
        await db.SaveChangesAsync(ct);
        return seller;
    }

    /// <summary>
    /// Привязка продавца к учётной записи по правилу манифеста. Пользователь ищется прямо в
    /// таблице Identity — <c>UserManager</c> в консольном инструменте не зарегистрирован
    /// (AddIdentity живёт только в Market.Web), а для поиска по email он и не нужен.
    /// </summary>
    private async Task AttachAccountAsync(Seller seller, ManifestSeller? rule, ImportReport report, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rule?.UserEmail) || !_warnedSellers.Add(seller.Slug.Value))
        {
            return;
        }

        var normalizedEmail = rule.UserEmail.Trim().ToUpperInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);
        if (user is null)
        {
            report.ManifestWarnings.Add($"{seller.Slug.Value}: учётной записи {rule.UserEmail} нет на этом окружении — продавец без кабинета");
            return;
        }

        if (seller.UserId == user.Id)
        {
            return;
        }

        if (seller.UserId is not null)
        {
            report.ManifestWarnings.Add($"{seller.Slug.Value}: у продавца уже есть другая учётная запись — не перепривязан");
            return;
        }

        var takenBy = await db.Sellers.FirstOrDefaultAsync(s => s.UserId == user.Id, ct);
        if (takenBy is not null)
        {
            report.ManifestWarnings.Add($"{seller.Slug.Value}: учётная запись {rule.UserEmail} уже принадлежит продавцу «{takenBy.Name}» — не привязан");
            return;
        }

        seller.AttachAccount(user.Id);
        report.SellersLinked++;
    }

    /// <summary>
    /// Категория, назначенная манифестом: ищется среди существующих по slug, иначе создаётся
    /// по названию из манифеста. Нет ни того, ни другого — ошибка карточки, товар пропускается
    /// с причиной в отчёте (не «Без категории»: манифест просил конкретную).
    /// </summary>
    private async Task<Category> ResolveManifestCategoryAsync(string categorySlug, ImportReport report, CancellationToken ct)
    {
        var slug = Slug.Create(categorySlug.ToLowerInvariant());
        var existing = await db.Categories.FirstOrDefaultAsync(c => c.Slug == slug, ct);
        if (existing is not null)
        {
            return existing;
        }

        if (!manifest.Categories.TryGetValue(categorySlug, out var title) || string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException($"категория «{categorySlug}» из манифеста не существует и не описана в разделе categories");
        }

        var category = new Category(slug, title, _nextCategoryDisplayOrder++);
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        report.CategoriesCreated++;
        return category;
    }

    private async Task<Category> UpsertCategoryAsync(SourceCategory raw, ImportReport report, CancellationToken ct)
    {
        var slug = Slug.Create(raw.Slug.ToLowerInvariant());
        var existing = await db.Categories.FirstOrDefaultAsync(c => c.Slug == slug, ct);
        if (existing is not null)
        {
            existing.UpdateDetails(raw.Title, existing.DisplayOrder);
            report.CategoriesUpdated++;
            return existing;
        }

        var category = new Category(slug, raw.Title, _nextCategoryDisplayOrder++);
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        report.CategoriesCreated++;
        return category;
    }

    private async Task<Category> GetOrCreateUncategorizedAsync(ImportReport report, CancellationToken ct)
    {
        if (_uncategorized is not null)
        {
            return _uncategorized;
        }

        var slug = Slug.Create(UncategorizedSlug);
        var existing = await db.Categories.FirstOrDefaultAsync(c => c.Slug == slug, ct);
        if (existing is not null)
        {
            _uncategorized = existing;
            return existing;
        }

        var category = new Category(slug, UncategorizedName, _nextCategoryDisplayOrder++);
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        report.CategoriesCreated++;
        _uncategorized = category;
        return category;
    }

    private async Task UpsertProductAsync(
        string slug, SourceProduct raw, Seller seller, Category category, ImportReport report, CancellationToken ct)
    {
        // Публичный адрес площадки — только строчные: витрина отправляет иной регистр 301 на
        // строчный вид и ищет запись уже по нему. Slug источника (регистр смешанный) остаётся
        // ключом карточки и именем папки фото, в базу уходит строчный.
        var productSlug = Slug.Create(slug.ToLowerInvariant());
        var items = raw.Options.SelectMany(g => g.Items).ToList();
        var stockQuantity = items.Count == 0 ? 0 : items.Sum(item => Math.Max(0, item.Quantity));
        var isAvailable = items.Any(item => item.IsAvailable);
        var summary = BuildSummary(raw.Description, raw.Content);
        var html = HtmlSanitizer.Sanitize(raw.Content);
        var sku = raw.Article ?? string.Empty;
        var priceKopecks = raw.Price * 100;

        var product = await db.Products
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Slug == productSlug, ct);

        if (product is not null)
        {
            product.UpdateDetails(category, raw.Title, sku, summary, html, priceKopecks, stockQuantity);
            report.ProductsUpdated++;
        }
        else
        {
            product = new Product(productSlug, seller, category, raw.Title, sku, summary, html, priceKopecks, stockQuantity);
            db.Products.Add(product);
            report.ProductsCreated++;
        }

        if (isAvailable)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        // Тот же приём поиска правила, что UpsertSellerAsync (ключ манифеста — исходный slug
        // магазина, сравнение без учёта регистра): пустой манифест или пустое поле правила
        // производителя не значащим считается — прежнее значение (в т.ч. поставленное вручную
        // в кабинете) повторным импортом не затирается.
        manifest.Sellers.TryGetValue(raw.Shop!.Slug, out var sellerRule);
        if (!string.IsNullOrWhiteSpace(sellerRule?.Manufacturer))
        {
            product.SetManufacturer(sellerRule.Manufacturer);
        }

        if (items.Count > 1)
        {
            foreach (var item in items)
            {
                product.UpsertVariant(item.ResolveCode(), item.Name is { Length: > 0 } n ? n : raw.Title, item.Price * 100, Math.Max(0, item.Quantity));
                report.VariantsUpserted++;
            }
        }

        await ImportImagesAsync(product, raw, slug, report, ct);

        await db.SaveChangesAsync(ct);
    }

    private async Task ImportImagesAsync(Product product, SourceProduct raw, string slug, ImportReport report, CancellationToken ct)
    {
        for (var i = 0; i < raw.Images.Count; i++)
        {
            var sourcePath = raw.Images[i];
            if (string.IsNullOrWhiteSpace(sourcePath))
            {
                continue;
            }

            var original = await source.DownloadImageAsync(sourcePath, ct);
            if (original is null)
            {
                report.SkippedImages.Add((slug, $"фото {i + 1}: не скачано"));
                continue;
            }

            if (manifest.RecolorBlueToGreen)
            {
                var recolored = HueRecolor.BlueToGreen(original);
                if (!ReferenceEquals(recolored, original))
                {
                    report.ImagesRecolored++;
                }

                original = recolored;
            }

            var processed = imageProcessor.ProcessProductImage(
                original, importOptions.ImageOutputDirectory, slug, (i + 1).ToString());
            if (processed is null)
            {
                report.SkippedImages.Add((slug, $"фото {i + 1}: формат не распознан"));
                continue;
            }

            product.UpsertImage(i, processed.RelativePath, processed.Width, processed.Height);
            report.ImagesProcessed++;
        }
    }

    private async Task<int> DeactivateMissingProductsAsync(HashSet<string> seenSlugs, CancellationToken ct)
    {
        var activeProducts = await db.Products.Where(p => p.IsActive).ToListAsync(ct);
        var missing = activeProducts.Where(p => !seenSlugs.Contains(p.Slug.Value)).ToList();

        foreach (var product in missing)
        {
            product.Deactivate();
        }

        if (missing.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        return missing.Count;
    }

    private static string BuildSummary(string? description, string? content)
    {
        var source = !string.IsNullOrWhiteSpace(description) ? description : StripTags(content ?? string.Empty);
        var flat = System.Text.RegularExpressions.Regex.Replace(StripTags(source), @"\s+", " ").Trim();
        const int maxLength = 300;
        if (flat.Length <= maxLength)
        {
            return flat;
        }

        var cut = flat[..maxLength];
        var lastSpace = cut.LastIndexOf(' ');
        if (lastSpace > 0)
        {
            cut = cut[..lastSpace];
        }

        return cut.TrimEnd() + "…";
    }

    private static string StripTags(string html) =>
        System.Text.RegularExpressions.Regex.Replace(html, "<[^>]*>", string.Empty);
}
