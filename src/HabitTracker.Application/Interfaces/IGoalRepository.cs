using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IGoalRepository
{
    Task<Goal?> GetByIdAsync(int userId, int goalId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int userId, int goalId, CancellationToken cancellationToken);

    Task<int> CountByUserIdAsync(int userId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageByUserIdAsync(
        int userId, string? search, int page, int pageSize, CancellationToken cancellationToken);

    // --- Moderation: these ignore the owner, so only moderator/admin services may call them. ---

    Task<Goal?> GetByIdForModerationAsync(int goalId, CancellationToken cancellationToken);

    /// <summary>Goals of all users (owner loaded), optionally filtered by owner and text.</summary>
    Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageForModerationAsync(
        int? userId, string? search, int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(Goal goal, CancellationToken cancellationToken);

    void Remove(Goal goal);
}
