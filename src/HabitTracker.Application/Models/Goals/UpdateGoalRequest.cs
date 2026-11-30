using HabitTracker.Domain;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HabitTracker.Application.Models.Goals;

public sealed class UpdateGoalRequest
{
    [Required]
    [MaxLength(Goal.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(Goal.DescriptionMaxLength)]
    public string? Description { get; init; }
}
