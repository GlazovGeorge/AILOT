using Market.Application;
using Microsoft.AspNetCore.OutputCaching;

namespace Market.Web.Caching;

/// <inheritdoc cref="ICatalogCacheInvalidator"/>
internal sealed class OutputCacheCatalogInvalidator(IOutputCacheStore store, ILogger<OutputCacheCatalogInvalidator> logger)
    : ICatalogCacheInvalidator
{
    public Task InvalidateProductAsync(
        string productSlug, IReadOnlyCollection<string> categorySlugs, string sellerSlug,
        CancellationToken cancellationToken)
    {
        var tags = new List<string> { $"product:{productSlug}", $"seller:{sellerSlug}", "sitemap" };
        tags.AddRange(categorySlugs.Select(slug => $"category:{slug}"));
        return EvictAllAsync(tags, cancellationToken);
    }

    public Task InvalidateCategoryAsync(string categorySlug, CancellationToken cancellationToken) =>
        EvictAllAsync([$"category:{categorySlug}", "home", "sitemap"], cancellationToken);

    public Task InvalidateSellerProfileAsync(string sellerSlug, CancellationToken cancellationToken) =>
        EvictAllAsync([$"seller:{sellerSlug}", "sitemap"], cancellationToken);

    public Task InvalidateSellerStateAsync(
        string sellerSlug, IReadOnlyCollection<string> productSlugs, IReadOnlyCollection<string> categorySlugs,
        CancellationToken cancellationToken)
    {
        var tags = new List<string> { $"seller:{sellerSlug}", "catalog", "home", "sitemap" };
        tags.AddRange(productSlugs.Select(slug => $"product:{slug}"));
        tags.AddRange(categorySlugs.Select(slug => $"category:{slug}"));
        return EvictAllAsync(tags, cancellationToken);
    }

    public Task InvalidatePageAsync(string pageSlug, CancellationToken cancellationToken) =>
        EvictAllAsync([$"page:{pageSlug}", "sitemap"], cancellationToken);

    public Task InvalidateHomeAsync(CancellationToken cancellationToken) =>
        EvictAllAsync(["home"], cancellationToken);

    public Task InvalidateSiteAsync(CancellationToken cancellationToken) =>
        // Перечень — политики вывода кэша в Program.cs: именованные теги покрывают все публичные
        // страницы, отдельного тега «всё сразу» кэш не заводит.
        EvictAllAsync(["home", "catalog", "category", "product", "seller", "page", "sitemap"], cancellationToken);

    // Каждый тег сбрасывается своим вызовом, и неудача одного не прерывает остальные — частичный
    // сброс всё равно лучше, чем ничего. Исключение никогда не долетает до вызывающей стороны:
    // сброс кэша — сопутствующее действие, а не часть транзакции сохранения.
    private async Task EvictAllAsync(IReadOnlyCollection<string> tags, CancellationToken cancellationToken)
    {
        foreach (var tag in tags.Distinct())
        {
            try
            {
                await store.EvictByTagAsync(tag, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Не удалось сбросить кэш витрины по тегу {Tag}.", tag);
            }
        }
    }
}
