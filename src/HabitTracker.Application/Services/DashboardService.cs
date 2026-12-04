using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models.Dashboard;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

/// <summary>
/// Builds the weekly dashboard from Goals, Habits and HabitCompletions.
/// Rewards: DailyReward for every completed day + WeeklyReward when all 7 days of the week are completed.
/// </summary>
public sealed class DashboardService
{
    private const int DaysInWeek = 7;

    private readonly IGoalRepository _goalRepository;
    private readonly IHabitRepository _habitRepository;
    private readonly ICurrentUser _currentUser;

    public DashboardService(IGoalRepository goalRepository, IHabitRepository habitRepository, ICurrentUser currentUser)
    {
        _goalRepository = goalRepository;
        _habitRepository = habitRepository;
        _currentUser = currentUser;
    }

    public async Task<DashboardResponse> GetAsync(DashboardQuery query, CancellationToken cancellationToken)
    {
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly date = query.Date ?? today;

        // DayOfWeek: Sunday = 0, Monday = 1 ... -> days passed since Monday.
        int daysSinceMonday = ((int)date.DayOfWeek + 6) % DaysInWeek;
        DateOnly weekStart = date.AddDays(-daysSinceMonday);
        DateOnly weekEnd = weekStart.AddDays(DaysInWeek - 1);

        int goalCount = await _goalRepository.CountByUserIdAsync(_currentUser.UserId, cancellationToken);
        IReadOnlyList<Habit> habits = await _habitRepository.GetAllWithCompletionsByUserIdAsync(
            _currentUser.UserId, cancellationToken);

        List<DashboardHabitResponse> habitStats = habits
            .Select(habit => BuildHabitStats(habit, weekStart, weekEnd, today))
            .ToList();

        int completed = habitStats.Sum(stats => stats.CompletionsThisWeek);
        int possible = habits.Count * DaysInWeek;

        return new DashboardResponse
        {
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            GoalCount = goalCount,
            HabitCount = habits.Count,
            CompletionsThisWeek = completed,
            PossibleCompletionsThisWeek = possible,
            CompletionRate = possible == 0 ? 0 : Math.Round(100m * completed / possible, 1),
            RewardEarned = habitStats.Sum(stats => stats.TotalRewardEarned),
            BestCurrentStreak = habitStats.Count == 0 ? 0 : habitStats.Max(stats => stats.CurrentStreak),
            Habits = habitStats
        };
    }

    private static DashboardHabitResponse BuildHabitStats(
        Habit habit, DateOnly weekStart, DateOnly weekEnd, DateOnly today)
    {
        List<DateOnly> allDates = habit.HabitCompletions.Select(completion => completion.Date).ToList();
        List<DateOnly> weekDates = allDates
            .Where(date => date >= weekStart && date <= weekEnd)
            .Order()
            .ToList();

        decimal dailyRewardEarned = weekDates.Count * habit.DailyReward;
        bool completedWholeWeek = weekDates.Count == DaysInWeek;
        decimal weeklyBonusEarned = completedWholeWeek ? habit.WeeklyReward ?? 0 : 0;

        return new DashboardHabitResponse
        {
            GoalId = habit.GoalId,
            GoalName = habit.Goal.Name,
            HabitId = habit.Id,
            HabitName = habit.Name,
            CompletedDates = weekDates,
            CompletionsThisWeek = weekDates.Count,
            CurrentStreak = StreakCalculator.CurrentStreak(allDates, today),
            LongestStreak = StreakCalculator.LongestStreak(allDates),
            DailyRewardEarned = dailyRewardEarned,
            WeeklyBonusEarned = weeklyBonusEarned,
            TotalRewardEarned = dailyRewardEarned + weeklyBonusEarned
        };
    }
}
