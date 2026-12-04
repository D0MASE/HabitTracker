using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal static class QueryableExtensions
{
    /// <summary>
    /// Runs two SQL queries: COUNT(*) of all matching rows and one page (OFFSET/LIMIT).
    /// The query must already be ordered, otherwise pages are not stable.
    /// </summary>
    public static async Task<(IReadOnlyList<T> Items, int TotalCount)> ToPageAsync<T>(
        this IOrderedQueryable<T> query, int page, int pageSize, CancellationToken cancellationToken)
    {
        int totalCount = await query.CountAsync(cancellationToken);

        List<T> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
