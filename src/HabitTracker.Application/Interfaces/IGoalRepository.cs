using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IGoalRepository
{
    Task<Goal?> GetByIdAsync(int goalId, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageByUserIdAsync(
        int userId, int page, int pageSize, CancellationToken cancellationToken);
    Task AddAsync(Goal goal, CancellationToken cancellationToken);
    void Remove(Goal goal);

}