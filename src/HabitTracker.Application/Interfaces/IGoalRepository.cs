using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IGoalRepository
{
    Task<Goal?> GetByIdAsync(int goalId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Goal>> GetByUserIdAsync(int userId, CancellationToken cancellationToken);
    Task AddAsync(Goal goal, CancellationToken cancellationToken);
    void Remove(Goal goal);

}