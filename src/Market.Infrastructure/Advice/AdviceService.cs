using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Market.Infrastructure.Advice;

/// <inheritdoc cref="IAdviceService"/>
internal sealed class AdviceService(
    IProductAdvisor advisor,
    MarketDbContext db,
    IOptions<AdviceOptions> options,
    AdviceConcurrencyGate concurrencyGate,
    ILogger<AdviceService> logger) : IAdviceService
{
    private static readonly AdviceOutcome FallbackOutcome = new([], FellBackToSearch: true);

    public async Task<AdviceOutcome> GetAdviceAsync(string request, CancellationToken cancellationToken)
    {
        if (!concurrencyGate.TryEnter())
        {
            // Уже столько же одновременных обращений, сколько разрешено — не в очередь и не 5xx,
            // а тот же честный путь отступления, что и при недоступности самой службы.
            return FallbackOutcome;
        }

        try
        {
            return await GetAdviceCoreAsync(request, cancellationToken);
        }
        finally
        {
            concurrencyGate.Release();
        }
    }

    private async Task<AdviceOutcome> GetAdviceCoreAsync(string request, CancellationToken cancellationToken)
    {
        var result = await SuggestWithTimeoutAsync(request, cancellationToken);
        if (result.ServiceUnavailable || result.Articles.Count == 0)
        {
            return FallbackOutcome;
        }

        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && !p.HiddenByOwner && p.Seller.State == SellerState.Active
                && result.Articles.Contains(p.Sku))
            .Include(p => p.Images)
            .ToListAsync(cancellationToken);

        var bySku = products.ToDictionary(p => p.Sku);
        var ordered = new List<Product>(result.Articles.Count);
        var missing = new List<string>();

        foreach (var article in result.Articles)
        {
            if (bySku.TryGetValue(article, out var product))
            {
                ordered.Add(product);
            }
            else
            {
                missing.Add(article);
            }
        }

        if (missing.Count > 0)
        {
            // Текст запроса покупателя в лог не попадает — только сами артикулы.
            logger.LogWarning(
                "Служба подбора вернула {Count} артикулов, которых нет в БД: {Articles}",
                missing.Count, string.Join(", ", missing));
        }

        return ordered.Count == 0 ? FallbackOutcome : new AdviceOutcome(ordered, FellBackToSearch: false);
    }

    private async Task<AdviceResult> SuggestWithTimeoutAsync(string request, CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(TimeSpan.FromSeconds(options.Value.TimeoutSeconds));

        try
        {
            return await advisor.SuggestAsync(request, timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AdviceResult([], ServiceUnavailable: true);
        }
    }
}
