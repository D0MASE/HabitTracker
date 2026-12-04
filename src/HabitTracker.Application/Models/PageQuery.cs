using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models;

/// <summary>
/// Common paging parameters (?page=2&amp;pageSize=10) for every list endpoint.
/// </summary>
public abstract class PageQuery
{
    [Range(1, 10000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}
