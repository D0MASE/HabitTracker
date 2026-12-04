using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Moderation;

/// <summary>GET /api/moderation/goals?search=...&amp;userId=3</summary>
public sealed class ModerationGoalQuery : PageQuery
{
    [MaxLength(Goal.NameMaxLength)]
    public string? Search { get; init; }

    [Range(1, int.MaxValue)]
    public int? UserId { get; init; }
}
