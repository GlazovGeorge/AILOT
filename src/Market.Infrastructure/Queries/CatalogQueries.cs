using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <inheritdoc cref="ICatalogQueries"/>
internal sealed class CatalogQueries(MarketDbContext db) : ICatalogQueries
{
    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken);

    public async Task<Paged<Product>> GetCatalogAsync(int page, CancellationToken cancellationToken) =>
        await QueryAsync(new CatalogQuery(), page, cancellationToken);

    public async Task<Paged<Product>> QueryAsync(CatalogQuery query, int page, CancellationToken cancellationToken) =>
        await ToPagedAsync(Sorted(Filtered(query), query.Sort), page, cancellationToken);

    public async Task<CatalogFacets> GetFacetsAsync(CatalogQuery query, CancellationToken cancellationToken)
    {
        var totalCount = await Filtered(query).CountAsync(cancellationToken);

        // Продавцы, производители, границы цены и характеристики — по срезу без фильтра по
        // продавцу, цене, производителю и характеристикам: панель показывает, что ещё можно
        // выбрать, а не только то, что уже выбрано.
        var scope = Filtered(query with
        {
            SellerId = null, MinPriceKopecks = null, MaxPriceKopecks = null, Manufacturer = null, Parameters = [],
        });

        // Счёт по идентификатору продавца, имена — вторым запросом: slug — объект-значение,
        // и в ключе группировки EF его не переводит.
        var counts = await scope
            .GroupBy(p => p.SellerId)
            .Select(g => new { SellerId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var sellerIds = counts.Select(c => c.SellerId).ToList();
        var sellersById = await db.Sellers.AsNoTracking()
            .Where(s => sellerIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);
        var sellers = counts
            .Where(c => sellersById.ContainsKey(c.SellerId))
            .Select(c => new CatalogFacetSeller(c.SellerId, sellersById[c.SellerId].Slug.Value, sellersById[c.SellerId].Name, c.Count))
            .OrderBy(s => s.Name)
            .ToList();

        var bounds = await scope
            .GroupBy(_ => 1)
            .Select(g => new { Min = g.Min(p => p.PriceKopecks), Max = g.Max(p => p.PriceKopecks) })
            .FirstOrDefaultAsync(cancellationToken);

        // Тот же приём, что счёт продавцов выше: сперва анонимный тип, запись — уже в памяти —
        // EF не переводит конструктор record прямо в проекции GroupBy этого провайдера.
        var manufacturerCounts = await scope
            .Where(p => p.Manufacturer != "")
            .GroupBy(p => p.Manufacturer)
            .Select(g => new { Name = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var manufacturers = manufacturerCounts
            .Select(m => new CatalogFacetManufacturer(m.Name, m.Count))
            .OrderBy(m => m.Name)
            .ToList();

        IReadOnlyList<CatalogFacetCharacteristic> characteristics = query.CategoryId is null
            ? []
            : await CharacteristicsAsync(scope, cancellationToken);

        return new CatalogFacets(totalCount, bounds?.Min, bounds?.Max, sellers, manufacturers, characteristics);
    }

    /// <summary>
    /// Характеристики и их значения у товаров среза, со счётом — только характеристики,
    /// заполненные хотя бы у одного товара; порядок — как в словаре, значения — по алфавиту.
    /// </summary>
    private async Task<IReadOnlyList<CatalogFacetCharacteristic>> CharacteristicsAsync(
        IQueryable<Product> scope, CancellationToken cancellationToken)
    {
        var productIds = scope.Select(p => p.Id);
        var counts = await db.ProductParameters.AsNoTracking()
            .Where(pp => productIds.Contains(pp.ProductId))
            .GroupBy(pp => new { pp.CharacteristicId, pp.Value })
            .Select(g => new { g.Key.CharacteristicId, g.Key.Value, Count = g.Count() })
            .ToListAsync(cancellationToken);
        if (counts.Count == 0)
        {
            return [];
        }

        var characteristicIds = counts.Select(c => c.CharacteristicId).Distinct().ToList();
        var characteristicsById = await db.DictionaryValues.AsNoTracking()
            .Where(d => characteristicIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, cancellationToken);

        return counts
            .Where(c => characteristicsById.ContainsKey(c.CharacteristicId))
            .GroupBy(c => c.CharacteristicId)
            .Select(g => new CatalogFacetCharacteristic(
                g.Key,
                characteristicsById[g.Key].Value,
                g.Select(v => new CatalogFacetCharacteristicValue(v.Value, v.Count)).OrderBy(v => v.Value).ToList()))
            .OrderBy(c => characteristicsById[c.CharacteristicId].Order)
            .ToList();
    }

    private IQueryable<Product> Filtered(CatalogQuery query)
    {
        var products = ActiveProducts();
        if (query.CategoryId is int categoryId)
        {
            products = products.Where(p => p.CategoryId == categoryId);
        }

        if (query.SellerId is int sellerId)
        {
            products = products.Where(p => p.SellerId == sellerId);
        }

        if (query.MinPriceKopecks is long min)
        {
            products = products.Where(p => p.PriceKopecks >= min);
        }

        if (query.MaxPriceKopecks is long max)
        {
            products = products.Where(p => p.PriceKopecks <= max);
        }

        if (query.OrderableOnly)
        {
            products = products.Where(p => p.Availability == AvailabilityMode.MadeToOrder || p.StockQuantity > 0);
        }

        if (query.Manufacturer is string manufacturer)
        {
            products = products.Where(p => p.Manufacturer == manufacturer);
        }

        // Несколько значений одной характеристики — «или» (та же характеристика, любое из
        // выбранных значений); разные характеристики — «и» (каждая группа сужает выборку своим Where).
        foreach (var group in query.Parameters.GroupBy(f => f.CharacteristicId))
        {
            var characteristicId = group.Key;
            var values = group.Select(f => f.Value).ToList();
            products = products.Where(p => p.Parameters.Any(
                pp => pp.CharacteristicId == characteristicId && values.Contains(pp.Value)));
        }

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var pattern = "%" + EscapeLike(query.Text) + "%";
            products = products.Where(p =>
                EF.Functions.ILike(p.Name, pattern, @"\") ||
                EF.Functions.ILike(p.Sku, pattern, @"\") ||
                EF.Functions.ILike(p.ShortDescription, pattern, @"\"));
        }

        return products;
    }

    private static IOrderedQueryable<Product> Sorted(IQueryable<Product> products, CatalogSort sort) => sort switch
    {
        CatalogSort.PriceAsc => products.OrderBy(p => p.PriceKopecks).ThenBy(p => p.Name),
        CatalogSort.PriceDesc => products.OrderByDescending(p => p.PriceKopecks).ThenBy(p => p.Name),
        CatalogSort.Newest => products.OrderByDescending(p => p.Id),
        _ => products.OrderBy(p => p.Name),
    };

    public async Task<(Category Category, Paged<Product> Products)?> GetCategoryAsync(
        string categorySlug, int page, CancellationToken cancellationToken)
    {
        Slug slug;
        try
        {
            slug = Slug.Create(categorySlug);
        }
        catch (ArgumentException)
        {
            return null;
        }

        var category = await db.Categories.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var products = await QueryAsync(new CatalogQuery(CategoryId: category.Id), page, cancellationToken);
        return (category, products);
    }

    public Task<IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>>> GetPromotionsForProductsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken) =>
        Catalog.CartPricingService.PromotionsByProductIdAsync(db, productIds.ToList(), cancellationToken);

    public async Task<IReadOnlySet<int>> GetProductIdsWithVariantsAsync(
        IReadOnlyCollection<int> productIds, CancellationToken cancellationToken) =>
        (await db.ProductVariants
            .AsNoTracking()
            .Where(v => productIds.Contains(v.ProductId))
            .Select(v => v.ProductId)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet();

    public async Task<Product?> GetProductAsync(string productSlug, CancellationToken cancellationToken)
    {
        Slug slug;
        try
        {
            slug = Slug.Create(productSlug);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return await ActiveProducts()
            .Where(p => p.Slug == slug)
            .Include(p => p.Seller)
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Images)
            .Include(p => p.Parameters.OrderBy(pp => pp.Order)).ThenInclude(pp => pp.Characteristic)
            .Include(p => p.Documents)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Paged<Product>> SearchAsync(string query, int page, CancellationToken cancellationToken) =>
        await QueryAsync(new CatalogQuery(Text: query), page, cancellationToken);

    public async Task<(int ProductCount, IReadOnlyList<Product> Sample)> GetHomeSampleAsync(
        int sampleSize, CancellationToken cancellationToken)
    {
        var query = ActiveProducts();
        var count = await query.CountAsync(cancellationToken);
        var sample = await query
            .OrderBy(p => p.Name)
            .Take(sampleSize)
            .Include(p => p.Images)
            .Include(p => p.Seller)
            .ToListAsync(cancellationToken);

        return (count, sample);
    }

    public async Task<IReadOnlyDictionary<int, int>> GetCategoryProductCountsAsync(CancellationToken cancellationToken) =>
        await ActiveProducts()
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

    public async Task<IReadOnlyList<string>> GetActiveProductSlugsAsync(CancellationToken cancellationToken) =>
        await ActiveProducts().Select(p => p.Slug.Value).ToListAsync(cancellationToken);

    public async Task<int> GetCategorySellerCountAsync(int categoryId, CancellationToken cancellationToken) =>
        await ActiveProducts()
            .Where(p => p.CategoryId == categoryId)
            .Select(p => p.SellerId)
            .Distinct()
            .CountAsync(cancellationToken);

    private static string EscapeLike(string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");

    private IQueryable<Product> ActiveProducts() =>
        db.Products.AsNoTracking()
            .Where(p => p.IsActive && !p.HiddenByOwner && p.Seller.State == SellerState.Active);

    private static Task<Paged<Product>> ToPagedAsync(
        IOrderedQueryable<Product> query, int page, CancellationToken cancellationToken) =>
        // Продавец нужен спискам витрины для отметки «Производство …» — тот же самый join,
        // что и так делает GetFacetsAsync, здесь оседает на уже отпагинированной странице.
        Paging.ToPagedAsync(query.Include(p => p.Images).Include(p => p.Seller), page, cancellationToken);
}
