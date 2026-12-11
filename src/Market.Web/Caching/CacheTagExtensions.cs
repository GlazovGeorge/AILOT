using Microsoft.AspNetCore.OutputCaching;

namespace Market.Web.Caching;

/// <summary>
/// Помечает текущий ответ тегом сущности (товар, категория, продавец) — точечный сброс из
/// кабинета продавца и консоли владельца бьёт именно по этим тегам, не по кэшу целиком.
/// </summary>
public static class CacheTagExtensions
{
    public static void AddCacheTag(this HttpContext httpContext, string tag)
    {
        var feature = httpContext.Features.Get<IOutputCacheFeature>();
        feature?.Context.Tags.Add(tag);
    }
}
