using System.Text.Json.Serialization;
using Market.Application;
using Market.Web.Media;

namespace Market.Web.Cart;

/// <summary>
/// Строка ответа <c>POST /cart/lines</c>. Адреса товара, продавца и фотографии строятся здесь —
/// только <c>Market.Web</c> знает конвенцию маршрутов и путей к файлам (<see cref="ProductImageUrl"/>).
/// </summary>
public sealed record CartLineResponse(
    [property: JsonPropertyName("p")] int ProductId,
    [property: JsonPropertyName("v")] int? VariantId,
    string ProductName,
    string? VariantName,
    string Sku,
    string Url,
    string ImageUrl,
    long UnitKopecks,
    long ListPriceKopecks,
    long DiscountKopecks,
    int Quantity,
    long TotalKopecks,
    int SellerId,
    string SellerName,
    string SellerUrl,
    bool Available,
    string? Reason,
    string? AvailabilityNote,
    string SellerPaymentTerms,
    string SellerDeliveryTerms)
{
    /// <summary>Строит строку ответа из строки, посчитанной <see cref="ICartPricingService"/>.</summary>
    public static CartLineResponse From(CartLine line) => new(
        line.ProductId,
        line.VariantId,
        line.ProductName,
        line.VariantName,
        line.Sku,
        $"/product/{line.ProductSlug.Value}",
        ProductImageUrl.Card(line.MainImage),
        line.UnitKopecks,
        line.ListPriceKopecks,
        line.DiscountKopecks,
        line.Quantity,
        line.TotalKopecks,
        line.SellerId,
        line.SellerName,
        $"/seller/{line.SellerSlug.Value}",
        line.Available,
        line.Reason,
        line.AvailabilityNote,
        line.SellerPaymentTerms,
        line.SellerDeliveryTerms);
}
