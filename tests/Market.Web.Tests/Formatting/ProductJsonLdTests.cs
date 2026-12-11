using System.Text.Json.Nodes;
using Market.Domain;
using Market.Web.Formatting;
using Microsoft.AspNetCore.Http;

namespace Market.Web.Tests.Formatting;

public class ProductJsonLdTests
{
    [Fact]
    public void Build_WithoutDiscount_UsesQuoteEffectivePrice()
    {
        var product = MakeProduct(priceKopecks: 10000);
        var quote = new PriceQuote(ListPriceKopecks: 10000, DiscountKopecks: 0);

        var json = JsonNode.Parse(ProductJsonLd.Build(MakeHttpContext(), product, quote))!;

        Assert.Equal("100.00", json["offers"]!["price"]!.GetValue<string>());
    }

    /// <summary>
    /// Регресс на факт, найденный тестировщиком в живой продукте: разметка однажды показала цену
    /// товара без скидки, пока страница рядом рисовала цену со скидкой той же акции. Цена в
    /// JSON-LD обязана идти из той же котировки, что и страница, а не из цены товара.
    /// </summary>
    [Fact]
    public void Build_WithDiscount_UsesQuoteEffectivePriceNotProductPrice()
    {
        var product = MakeProduct(priceKopecks: 10000);
        var quote = new PriceQuote(ListPriceKopecks: 10000, DiscountKopecks: 2000);

        var json = JsonNode.Parse(ProductJsonLd.Build(MakeHttpContext(), product, quote))!;

        Assert.Equal("80.00", json["offers"]!["price"]!.GetValue<string>());
    }

    [Fact]
    public void Build_UsesRequestSchemeAndHostForUrls()
    {
        var product = MakeProduct(priceKopecks: 50000);
        var quote = new PriceQuote(ListPriceKopecks: 50000, DiscountKopecks: 0);
        var context = MakeHttpContext(scheme: "https", host: "market.glazov.tech");

        var json = JsonNode.Parse(ProductJsonLd.Build(context, product, quote))!;

        Assert.Equal($"https://market.glazov.tech/product/{product.Slug.Value}", json["url"]!.GetValue<string>());
        Assert.Equal(
            $"https://market.glazov.tech/product/{product.Slug.Value}",
            json["offers"]!["url"]!.GetValue<string>());
    }

    [Fact]
    public void Build_OutOfStock_ReportsOutOfStockAvailability()
    {
        var product = MakeProduct(priceKopecks: 50000, stockQuantity: 0);
        var quote = new PriceQuote(ListPriceKopecks: 50000, DiscountKopecks: 0);

        var json = JsonNode.Parse(ProductJsonLd.Build(MakeHttpContext(), product, quote))!;

        Assert.Equal("https://schema.org/OutOfStock", json["offers"]!["availability"]!.GetValue<string>());
    }

    private static HttpContext MakeHttpContext(string scheme = "http", string host = "test.local")
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = scheme;
        context.Request.Host = new HostString(host);
        return context;
    }

    private static Product MakeProduct(long priceKopecks, int stockQuantity = 5)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var category = new Category(Slug.Create("cat-" + suffix), "Категория", 0);
        var seller = new Seller(
            Slug.Create("seller-" + suffix), "Продавец", "Описание", "Наличные", "Курьером");

        return new Product(
            Slug.Create("prod-" + suffix), seller, category, "Товар " + suffix, "sku-" + suffix,
            "Кратко", "<p>Полно</p>", priceKopecks, stockQuantity);
    }
}
