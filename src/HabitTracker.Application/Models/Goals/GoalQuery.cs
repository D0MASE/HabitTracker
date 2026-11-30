using System.ComponentModel.DataAnnotations;

namespace HabitTracker.Application.Models.Goals;

public sealed class GoalQuery
{
    [Range(1, 10000)]
    public int Page { get; init; } = 1;
    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}
