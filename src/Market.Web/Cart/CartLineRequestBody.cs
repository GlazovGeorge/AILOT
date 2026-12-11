using System.Text.Json.Serialization;

namespace Market.Web.Cart;

/// <summary>
/// Тело запроса <c>POST /cart/lines</c> — короткие имена полей на проводе (экономия на каждой
/// строке корзины), обычные имена в коде.
/// </summary>
public sealed record CartLineRequestBody(
    [property: JsonPropertyName("p")] int ProductId,
    [property: JsonPropertyName("v")] int? VariantId,
    [property: JsonPropertyName("q")] int Quantity);
