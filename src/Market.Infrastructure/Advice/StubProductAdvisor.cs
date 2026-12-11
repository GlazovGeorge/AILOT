using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Advice;

/// <summary>
/// Заглушка службы подбора, действует по умолчанию: не смотрит на текст запроса, а возвращает
/// несколько настоящих артикулов из БД — чтобы страница выдачи была живой в разработке и на
/// приёмке без внешней службы. Настоящий клиент — отдельная задача, регистрируется вместо неё.
/// </summary>
internal sealed class StubProductAdvisor(MarketDbContext db) : IProductAdvisor
{
    public async Task<AdviceResult> SuggestAsync(string request, CancellationToken cancellationToken)
    {
        var articles = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Seller.State == SellerState.Active && p.Sku != "")
            .OrderBy(p => p.Name)
            .Select(p => p.Sku)
            .Take(5)
            .ToListAsync(cancellationToken);

        return new AdviceResult(articles, ServiceUnavailable: false);
    }
}
