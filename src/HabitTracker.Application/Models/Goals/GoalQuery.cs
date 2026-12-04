using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Goals;

/// <summary>
/// GET /api/goals?page=1&amp;pageSize=10&amp;search=knyg
/// </summary>
public sealed class GoalQuery : PageQuery
{
    // Searches in goal name and description (case-insensitive).
    [MaxLength(Goal.NameMaxLength)]
    public string? Search { get; init; }
}
