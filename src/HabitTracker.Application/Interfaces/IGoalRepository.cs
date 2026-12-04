using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IGoalRepository
{
    Task<Goal?> GetByIdAsync(int userId, int goalId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int userId, int goalId, CancellationToken cancellationToken);

    Task<int> CountByUserIdAsync(int userId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageByUserIdAsync(
        int userId, string? search, int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(Goal goal, CancellationToken cancellationToken);

    void Remove(Goal goal);
}
