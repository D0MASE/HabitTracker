using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Goals;

public sealed class UpdateGoalRequest
{
    [Required]
    [MaxLength(Goal.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(Goal.DescriptionMaxLength)]
    public string? Description { get; init; }
}
