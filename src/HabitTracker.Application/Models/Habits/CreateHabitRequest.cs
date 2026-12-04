using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Habits;

public sealed class CreateHabitRequest
{
    [Required]
    [MaxLength(Habit.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(Habit.DescriptionMaxLength)]
    public string? Description { get; init; }

    // Nullable + [Required]: a missing value gives 400 instead of silently becoming 0.
    [Required]
    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? DailyReward { get; init; }

    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? WeeklyReward { get; init; }
}
