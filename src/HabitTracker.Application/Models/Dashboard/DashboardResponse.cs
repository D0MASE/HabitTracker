namespace HabitTracker.Application.Models.Dashboard;

/// <summary>
/// Weekly overview built from three entities: Goal, Habit and HabitCompletion.
/// </summary>
public sealed class DashboardResponse
{
    public DateOnly WeekStart { get; init; }
    public DateOnly WeekEnd { get; init; }

    public int GoalCount { get; init; }
    public int HabitCount { get; init; }

    public int CompletionsThisWeek { get; init; }
    public int PossibleCompletionsThisWeek { get; init; }

    // Percent, e.g. 71.4
    public decimal CompletionRate { get; init; }

    public decimal RewardEarned { get; init; }
    public int BestCurrentStreak { get; init; }

    public required IReadOnlyList<DashboardHabitResponse> Habits { get; init; }

    public List<LinkDto> Links { get; } = new();
}
