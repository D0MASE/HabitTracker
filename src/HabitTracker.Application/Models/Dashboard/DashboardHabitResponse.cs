namespace HabitTracker.Application.Models.Dashboard;

public sealed class DashboardHabitResponse
{
    public int GoalId { get; init; }
    public required string GoalName { get; init; }

    public int HabitId { get; init; }
    public required string HabitName { get; init; }

    public required IReadOnlyList<DateOnly> CompletedDates { get; init; }
    public int CompletionsThisWeek { get; init; }

    public int CurrentStreak { get; init; }
    public int LongestStreak { get; init; }

    public decimal DailyRewardEarned { get; init; }
    public decimal WeeklyBonusEarned { get; init; }
    public decimal TotalRewardEarned { get; init; }

    public List<LinkDto> Links { get; } = new();
}
