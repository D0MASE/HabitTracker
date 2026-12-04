using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Habits;

public sealed class UpdateHabitRequest
{
    [Required]
    [MaxLength(Habit.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(Habit.DescriptionMaxLength)]
    public string? Description { get; init; }

    [Required]
    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? DailyReward { get; init; }

    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? WeeklyReward { get; init; }
}
