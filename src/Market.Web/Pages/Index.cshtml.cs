using Market.Application;
using Market.Domain;
using Market.Infrastructure.Advice;
using Market.Web.Catalog;
using Market.Web.Options;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Home")]
[EnableRateLimiting("dynamic")]
public class IndexModel(
    ICatalogQueries catalogQueries, ISellerQueries sellerQueries, IPromoQueries promoQueries,
    IOptionsSnapshot<AdviceOptions> adviceOptions, IOptionsSnapshot<StorefrontOptions> storefrontOptions,
    ISeoRouteQueries seoRoutes)
    : PageModel
{
    public string H1 { get; private set; } = string.Empty;

    private const int SampleSize = 8;
    private const int CategorySampleSize = 8;
    private const int SellerSampleSize = 4;
    private const int HeroGallerySize = 3;
    private const int OwnProductsSize = 4;
    private const int LeadCategoryCount = 5;

    public IReadOnlyList<Banner> Banners { get; private set; } = [];

    public IReadOnlyList<HomeCollection> Collections { get; private set; } = [];

    public int ProductCount { get; private set; }

    public int SellerCount { get; private set; }

    public int CategoryCount { get; private set; }

    public IReadOnlyList<Product> Sample { get; private set; } = [];

    /// <summary>Первые товары выборки с фотографией — галерея первого экрана.</summary>
    public IReadOnlyList<Product> HeroGallery { get; private set; } = [];

    /// <summary>Подзаголовок первого экрана — из названий живых категорий, не выдуманный.</summary>
    public string Lead { get; private set; } = string.Empty;

    public IReadOnlyDictionary<int, PriceQuote> Prices { get; private set; } = new Dictionary<int, PriceQuote>();

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    /// <summary>Число активных товаров по категориям; категории без товаров в словаре нет.</summary>
    public IReadOnlyDictionary<int, int> CategoryCounts { get; private set; } = new Dictionary<int, int>();

    public IReadOnlyList<SellerSummary> Sellers { get; private set; } = [];

    /// <summary>Продавец блока «Производство …» — по настройке; <c>null</c>, блока нет.</summary>
    public Seller? OwnSeller { get; private set; }

    public IReadOnlyList<Product> OwnProducts { get; private set; } = [];

    /// <summary>
    /// Настоящий HTTP-клиент службы подбора пока не реализован — только заготовка,
    /// отвечающая «недоступно» при любом запросе. Доступность считаем тем же признаком,
    /// что выбирает реализацию в DI: адрес не задан — работает заглушка (отвечает всегда),
    /// адрес задан — работает нереализованный клиент (недоступен всегда).
    /// </summary>
    public bool IsAdviceAvailable { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Banners = await promoQueries.GetActiveBannersAsync(cancellationToken);
        Collections = (await promoQueries.GetVisibleCollectionsAsync(cancellationToken))
            .Where(c => c.Products.Count > 0)
            .ToList();

        (ProductCount, Sample) = await catalogQueries.GetHomeSampleAsync(SampleSize, cancellationToken);
        HeroGallery = PickHeroGallery(Sample);
        SellerCount = await sellerQueries.GetActiveSellerCountAsync(cancellationToken);

        var allCategories = await catalogQueries.GetCategoriesAsync(cancellationToken);
        Categories = allCategories.Take(CategorySampleSize).ToList();
        CategoryCount = allCategories.Count;
        CategoryCounts = await catalogQueries.GetCategoryProductCountsAsync(cancellationToken);
        Lead = BuildLead(allCategories, CategoryCounts);

        var allSellers = await sellerQueries.GetActiveSellersAsync(cancellationToken);
        Sellers = allSellers.Take(SellerSampleSize).ToList();

        await LoadOwnProductionAsync(cancellationToken);

        Prices = await StorefrontPrices.QuoteAsync(
            catalogQueries,
            Sample.Concat(Collections.SelectMany(c => c.Products)).Concat(OwnProducts),
            cancellationToken);

        IsAdviceAvailable = string.IsNullOrWhiteSpace(adviceOptions.Value.Address);
        H1 = await RouteSeo.ApplyAsync(ViewData, seoRoutes, "/", cancellationToken);
    }

    /// <summary>«N товаров» по правилам русского языка — подпись плитки категории и первого экрана.</summary>
    public static string CountLabel(int count) => Plural(count, "товар", "товара", "товаров");

    /// <summary>«N продавцов» — подпись первого экрана.</summary>
    public static string SellersLabel(int count) => Plural(count, "продавец", "продавца", "продавцов");

    private static string Plural(int count, string one, string few, string many)
    {
        var lastTwo = count % 100;
        var last = count % 10;
        var word = lastTwo is >= 11 and <= 14 ? many
            : last == 1 ? one
            : last is >= 2 and <= 4 ? few
            : many;
        return $"{count} {word}";
    }

    /// <summary>
    /// Галерея первого экрана — по одному товару с фото из разных категорий, чтобы три фото
    /// не оказались тремя антеннами подряд (выборка отсортирована по имени); не хватило
    /// категорий — добираем по порядку.
    /// </summary>
    private static IReadOnlyList<Product> PickHeroGallery(IReadOnlyList<Product> sample)
    {
        var withImages = sample.Where(p => p.Images.Count > 0).ToList();
        var picked = withImages.GroupBy(p => p.CategoryId).Select(g => g.First()).Take(HeroGallerySize).ToList();
        foreach (var product in withImages)
        {
            if (picked.Count >= HeroGallerySize)
            {
                break;
            }

            if (!picked.Contains(product))
            {
                picked.Add(product);
            }
        }

        return picked;
    }

    private async Task LoadOwnProductionAsync(CancellationToken cancellationToken)
    {
        var slug = storefrontOptions.Value.OwnSellerSlug;
        if (string.IsNullOrWhiteSpace(slug))
        {
            return;
        }

        var found = await sellerQueries.GetSellerAsync(slug, page: 1, cancellationToken);
        if (found is null || found.Value.Products.Items.Count == 0)
        {
            return;
        }

        OwnSeller = found.Value.Seller;
        OwnProducts = found.Value.Products.Items.Take(OwnProductsSize).ToList();
    }

    /// <summary>
    /// Подзаголовок собирается из самых наполненных категорий: «антенны, системы связи и
    /// дрон-детекторы». Пустой каталог — пустая строка, разметка тогда подставляет общую фразу.
    /// </summary>
    /// <summary>
    /// Строчная первая буква для середины фразы — только у обычного слова («Антенны» → «антенны»);
    /// аббревиатуры и коды («РЭБ», «БПЛА, дроны») не трогаются: вторая буква у них тоже заглавная.
    /// </summary>
    private static string LowerFirst(string name) =>
        name.Length < 2 || !char.IsLower(name[1]) ? name : char.ToLowerInvariant(name[0]) + name[1..];

    private static string BuildLead(IReadOnlyList<Category> categories, IReadOnlyDictionary<int, int> counts)
    {
        var names = categories
            .Where(c => counts.ContainsKey(c.Id))
            .OrderByDescending(c => counts[c.Id])
            .ThenBy(c => c.DisplayOrder)
            .Take(LeadCategoryCount)
            .Select(c => LowerFirst(c.Name))
            .ToList();

        return names.Count switch
        {
            0 => string.Empty,
            1 => names[0],
            _ => string.Join(", ", names[..^1]) + " и " + names[^1],
        };
    }
}
