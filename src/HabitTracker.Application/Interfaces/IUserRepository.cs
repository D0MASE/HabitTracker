using HabitTracker.Domain;

namespace HabitTracker.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken);

    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<(IReadOnlyList<User> Items, int TotalCount)> GetPageAsync(
        string? search, UserRole? role, int page, int pageSize, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);

    void Remove(User user);
}
