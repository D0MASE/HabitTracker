using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IHabitRepository
{
    // Returns the habit only if it belongs to the given goal and user (URL scoping).
    Task<Habit?> GetByIdAsync(int userId, int goalId, int habitId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int userId, int goalId, int habitId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Habit> Items, int TotalCount)> GetPageByGoalIdAsync(
        int goalId,
        string? search,
        decimal? minDailyReward,
        decimal? maxDailyReward,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    // For the dashboard: all user's habits with their goal and completions.
    Task<IReadOnlyList<Habit>> GetAllWithCompletionsByUserIdAsync(int userId, CancellationToken cancellationToken);

    Task AddAsync(Habit habit, CancellationToken cancellationToken);

    void Remove(Habit habit);
}
