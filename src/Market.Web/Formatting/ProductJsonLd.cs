using System.Text.Json.Nodes;
using Market.Domain;

namespace Market.Web.Formatting;

/// <summary>Строит JSON-LD <c>Product</c>+<c>Offer</c> для карточки товара — цена и наличие только из БД.</summary>
public static class ProductJsonLd
{
    /// <summary>
    /// Цена берётся из <paramref name="priceQuote"/> — той же котировки с учётом акций продавца, из
    /// которой страница рисует цену покупателю; наличие — из <paramref name="product"/>. Взять цену
    /// из самого товара нельзя: это цена до скидки, и при активной акции разметка разошлась бы с HTML.
    /// </summary>
    public static string Build(HttpContext httpContext, Product product, PriceQuote priceQuote)
    {
        var baseUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host}";
        var rubles = (priceQuote.EffectivePriceKopecks / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        var available = product.StockQuantity > 0;

        var document = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Product",
            ["name"] = product.Name,
            ["sku"] = product.Sku,
            ["url"] = $"{baseUrl}/product/{product.Slug.Value}",
            ["offers"] = new JsonObject
            {
                ["@type"] = "Offer",
                ["priceCurrency"] = "RUB",
                ["price"] = rubles,
                ["availability"] = available ? "https://schema.org/InStock" : "https://schema.org/OutOfStock",
                ["url"] = $"{baseUrl}/product/{product.Slug.Value}",
            },
        };

        if (!string.IsNullOrWhiteSpace(product.ShortDescription))
        {
            document["description"] = product.ShortDescription;
        }

        return document.ToJsonString();
    }
}
