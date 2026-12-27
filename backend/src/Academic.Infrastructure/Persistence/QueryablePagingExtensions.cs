using System.Linq.Expressions;
using Academic.Application.Common.Paging;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

public static class QueryablePagingExtensions
{
    /// <summary>
    /// Counts and slices in the database. Requiring an ordered query keeps pages stable.
    /// </summary>
    public static Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IOrderedQueryable<T> query, PageRequest request, CancellationToken cancellationToken = default) =>
        query.ToPagedResultAsync(request, item => item, cancellationToken);

    /// <summary>
    /// Like the overload above, reading only what the selector takes from each row of the page.
    /// </summary>
    public static async Task<PagedResult<TResult>> ToPagedResultAsync<T, TResult>(
        this IOrderedQueryable<T> query,
        PageRequest request,
        Expression<Func<T, TResult>> selector,
        CancellationToken cancellationToken = default)
    {
        var total = await query.CountAsync(cancellationToken);
        var offset = (long)(request.Page - 1) * request.PageSize;

        // A page past the end needs no query, and this also avoids an int overflow in Skip.
        IReadOnlyList<TResult> items = offset >= total
            ? []
            : await query.Skip((int)offset).Take(request.PageSize).Select(selector).ToListAsync(cancellationToken);

        return new PagedResult<TResult>(items, request.Page, request.PageSize, total);
    }
}
