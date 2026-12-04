using System.ComponentModel.DataAnnotations;
using HabitTracker.Domain;

namespace HabitTracker.Application.Models.Habits;

/// <summary>
/// GET /api/goals/{goalId}/habits?search=beg&amp;minDailyReward=1&amp;maxDailyReward=3
/// </summary>
public sealed class HabitQuery : PageQuery, IValidatableObject
{
    [MaxLength(Habit.NameMaxLength)]
    public string? Search { get; init; }

    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? MinDailyReward { get; init; }

    [Range(0d, (double)Habit.RewardMaxValue)]
    public decimal? MaxDailyReward { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinDailyReward > MaxDailyReward)
        {
            yield return new ValidationResult(
                "MinDailyReward can't be greater than MaxDailyReward.",
                [nameof(MinDailyReward), nameof(MaxDailyReward)]);
        }
    }
}
