using Market.Application;
using Microsoft.EntityFrameworkCore;

namespace Market.Infrastructure.Queries;

/// <summary>Общая постраничная выборка — 24 на страницу для всех витринных списков.</summary>
internal static class Paging
{
    public const int PageSize = 24;

    public static async Task<Paged<T>> ToPagedAsync<T>(IQueryable<T> query, int page, CancellationToken cancellationToken)
    {
        page = Math.Max(page, 1);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)PageSize);

        var items = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return new Paged<T>(items, page, totalPages);
    }
}
