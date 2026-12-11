using Market.Application;
using Market.Domain;
using Market.Web.Routing;

namespace Market.Web.Tests.Routing;

public class SitemapBuilderTests
{
    [Fact]
    public async Task BuildAsync_ListsFixedPagesCategoriesProductsSellersAndInfoPages()
    {
        var category = new Category(Slug.Create("detektory"), "Детекторы", 0);
        var seller = new Seller(Slug.Create("gagaring"), "Гагаринг", "Описание", "Наличные", "Курьером");
        var catalogQueries = new FakeCatalogQueries([category], ["yurka-1-2", "yurka-1-2vp"]);
        var sellerQueries = new FakeSellerQueries([new SellerSummary(seller, ProductCount: 2)]);
        var infoPageQueries = new FakeInfoPageQueries([new InfoPageNavItem("faq", "Вопросы и ответы")]);

        var xml = await SitemapBuilder.BuildAsync(
            "https://market.glazov.tech", catalogQueries, sellerQueries, infoPageQueries, CancellationToken.None);

        Assert.Contains("<loc>https://market.glazov.tech/</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/catalog</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/sellers</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/search</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/category/detektory</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/product/yurka-1-2</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/product/yurka-1-2vp</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/seller/gagaring</loc>", xml);
        Assert.Contains("<loc>https://market.glazov.tech/page/faq</loc>", xml);
    }

    [Fact]
    public async Task BuildAsync_NoCategoriesProductsSellersOrPages_ListsOnlyFixedPages()
    {
        var catalogQueries = new FakeCatalogQueries([], []);
        var sellerQueries = new FakeSellerQueries([]);
        var infoPageQueries = new FakeInfoPageQueries([]);

        var xml = await SitemapBuilder.BuildAsync(
            "https://market.glazov.tech", catalogQueries, sellerQueries, infoPageQueries, CancellationToken.None);

        Assert.DoesNotContain("/category/", xml);
        Assert.DoesNotContain("/product/", xml);
        Assert.DoesNotContain("/seller/", xml);
        Assert.DoesNotContain("/page/", xml);
        Assert.Contains("<loc>https://market.glazov.tech/</loc>", xml);
    }

    // Реализует только то, что зовёт SitemapBuilder — GetActiveProductSlugsAsync уже отдаёт
    // только активные слаги, поэтому фильтр «без неактивных» проверяется составом фикстуры,
    // не отдельным свойством-флагом на фейке.
    private sealed class FakeCatalogQueries(IReadOnlyList<Category> categories, IReadOnlyList<string> productSlugs)
        : ICatalogQueries
    {
        public Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(categories);

        public Task<IReadOnlyList<string>> GetActiveProductSlugsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(productSlugs);

        public Task<Paged<Product>> GetCatalogAsync(int page, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<(Category Category, Paged<Product> Products)?> GetCategoryAsync(
            string categorySlug, int page, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Product?> GetProductAsync(string productSlug, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Paged<Product>> SearchAsync(string query, int page, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<Paged<Product>> QueryAsync(CatalogQuery query, int page, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<CatalogFacets> GetFacetsAsync(CatalogQuery query, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<(int ProductCount, IReadOnlyList<Product> Sample)> GetHomeSampleAsync(
            int sampleSize, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyDictionary<int, int>> GetCategoryProductCountsAsync(CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<int> GetCategorySellerCountAsync(int categoryId, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyDictionary<int, IReadOnlyCollection<Promotion>>> GetPromotionsForProductsAsync(
            IReadOnlyCollection<int> productIds, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlySet<int>> GetProductIdsWithVariantsAsync(
            IReadOnlyCollection<int> productIds, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeSellerQueries(IReadOnlyList<SellerSummary> sellers) : ISellerQueries
    {
        public Task<IReadOnlyList<SellerSummary>> GetActiveSellersAsync(CancellationToken cancellationToken) =>
            Task.FromResult(sellers);

        public Task<int> GetActiveSellerCountAsync(CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<(Seller Seller, Paged<Product> Products)?> GetSellerAsync(
            string sellerSlug, int page, CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyDictionary<int, Seller>> GetByIdsAsync(
            IReadOnlyList<int> sellerIds, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

    private sealed class FakeInfoPageQueries(IReadOnlyList<InfoPageNavItem> navItems) : IInfoPageQueries
    {
        public Task<IReadOnlyList<InfoPageNavItem>> GetActiveNavItemsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(navItems);

        public Task<InfoPage?> GetActiveAsync(string slug, CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }
}
