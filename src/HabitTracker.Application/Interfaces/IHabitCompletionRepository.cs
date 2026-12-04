using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IHabitCompletionRepository
{
    // Returns the completion only if the whole chain user -> goal -> habit -> completion matches.
    Task<HabitCompletion?> GetByIdAsync(
        int userId, int goalId, int habitId, int completionId, CancellationToken cancellationToken);

    Task<bool> ExistsOnDateAsync(int habitId, DateOnly date, CancellationToken cancellationToken);

    Task<(IReadOnlyList<HabitCompletion> Items, int TotalCount)> GetPageByHabitIdAsync(
        int habitId, DateOnly? from, DateOnly? to, int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(HabitCompletion completion, CancellationToken cancellationToken);

    void Remove(HabitCompletion completion);
}
