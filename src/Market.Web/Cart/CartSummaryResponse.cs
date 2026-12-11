using Market.Application;

namespace Market.Web.Cart;

/// <summary>Ответ <c>POST /cart/lines</c> целиком.</summary>
public sealed record CartSummaryResponse(IReadOnlyList<CartLineResponse> Lines, long TotalKopecks, long AvailableTotalKopecks)
{
    /// <summary>Строит ответ из результата <see cref="ICartPricingService"/>.</summary>
    public static CartSummaryResponse From(CartSummary summary) => new(
        summary.Lines.Select(CartLineResponse.From).ToList(),
        summary.TotalKopecks,
        summary.AvailableTotalKopecks);
}
