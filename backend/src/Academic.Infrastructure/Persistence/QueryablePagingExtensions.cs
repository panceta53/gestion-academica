using Academic.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

public static class QueryablePagingExtensions
{
    /// <summary>
    /// Counts and slices in the database. Requiring an ordered query keeps pages stable.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IOrderedQueryable<T> query, PageRequest request, CancellationToken cancellationToken = default)
    {
        var total = await query.CountAsync(cancellationToken);
        var offset = (long)(request.Page - 1) * request.PageSize;

        // A page past the end needs no query, and this also avoids an int overflow in Skip.
        IReadOnlyList<T> items = offset >= total
            ? []
            : await query.Skip((int)offset).Take(request.PageSize).ToListAsync(cancellationToken);

        return new PagedResult<T>(items, request.Page, request.PageSize, total);
    }
}
