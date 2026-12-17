using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Api;

public class PageQuery
{
    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

internal static class Pagination
{
    public static async Task<PageResult<T>> ToPageAsync<T>(
        this IQueryable<T> query, PageQuery page, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var offset = (page.Page - 1) * page.PageSize;
        if (offset >= total)
        {
            return new PageResult<T>([], page.Page, page.PageSize, total);
        }

        var items = await query.Skip(offset).Take(page.PageSize)
            .ToListAsync(cancellationToken);
        return new PageResult<T>(items, page.Page, page.PageSize, total);
    }
}
