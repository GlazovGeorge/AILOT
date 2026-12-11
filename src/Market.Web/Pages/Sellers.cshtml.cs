using Market.Application;
using Market.Web.Caching;
using Market.Web.Seo;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;

namespace Market.Web.Pages;

[OutputCache(PolicyName = "Sellers")]
[EnableRateLimiting("dynamic")]
public class SellersModel(ISellerQueries sellerQueries, ISeoRouteQueries seoRoutes) : PageModel
{
    public IReadOnlyList<SellerSummary> Sellers { get; private set; } = [];

    public string H1 { get; private set; } = string.Empty;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Sellers = await sellerQueries.GetActiveSellersAsync(cancellationToken);

        // Список тегируется каждым показанным продавцом — правка одного продавца сбрасывает
        // именно его запись в списке, а не список целиком через общий тег политики кэша.
        foreach (var summary in Sellers)
        {
            HttpContext.AddCacheTag($"seller:{summary.Seller.Slug.Value}");
        }

        ViewData["Description"] =
            $"Все продавцы маркетплейса технических изделий — {Sellers.Count}: у каждого свой кабинет, свои условия оплаты и доставки.";
        H1 = await RouteSeo.ApplyAsync(ViewData, seoRoutes, "/sellers", cancellationToken);
    }
}
