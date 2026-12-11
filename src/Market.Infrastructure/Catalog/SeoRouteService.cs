using Market.Application;
using Market.Domain;
using Market.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Catalog;

/// <inheritdoc cref="ISeoRouteAdminService"/>
internal sealed class SeoRouteService(MarketDbContext db, ICatalogCacheInvalidator cacheInvalidator, IAuditLog auditLog)
    : ISeoRouteAdminService, ISeoRouteQueries
{
    public async Task<IReadOnlyList<SeoRouteAdminItem>> ListAsync(CancellationToken cancellationToken)
    {
        var stored = await db.SeoRoutes.AsNoTracking().ToDictionaryAsync(r => r.Route, cancellationToken);
        return SeoRoute.KnownRoutes
            .Select(route =>
            {
                var seo = stored.TryGetValue(route, out var found) ? found.Seo : SeoFields.Empty;
                return new SeoRouteAdminItem(route, seo.Title, seo.H1, seo.Description);
            })
            .ToList();
    }

    public async Task<SeoRouteOperationResult> UpdateAsync(
        string route, SeoInput input, string actingUserId, string actingUserName, CancellationToken cancellationToken)
    {
        SeoFields seo;
        try
        {
            seo = SeoFields.Parse(input.Title, input.H1, input.Description);
        }
        catch (ArgumentException ex)
        {
            return SeoRouteOperationResult.Failure(ex.Message);
        }

        var existing = await db.SeoRoutes.FirstOrDefaultAsync(r => r.Route == route, cancellationToken);
        if (existing is null)
        {
            try
            {
                db.SeoRoutes.Add(new SeoRoute(route, seo));
            }
            catch (ArgumentException ex)
            {
                return SeoRouteOperationResult.Failure(ex.Message);
            }
        }
        else
        {
            existing.SetSeo(seo);
        }

        await db.SaveChangesAsync(cancellationToken);

        // Служебные страницы кэшируются каждая своим тегом политики; правка редкая, сброс всего
        // публичного кэша дешевле отдельного механизма на четыре адреса.
        await cacheInvalidator.InvalidateSiteAsync(cancellationToken);
        await auditLog.WriteAsync(
            new AuditRecord(actingUserId, actingUserName, "SeoRouteUpdate", "SeoRoute", route, $"SEO площадки: «{route}» изменён"),
            cancellationToken);
        return SeoRouteOperationResult.Success();
    }

    public async Task<SeoFields> GetAsync(string route, CancellationToken cancellationToken)
    {
        var found = await db.SeoRoutes.AsNoTracking().FirstOrDefaultAsync(r => r.Route == route, cancellationToken);
        return found?.Seo ?? SeoFields.Empty;
    }
}
