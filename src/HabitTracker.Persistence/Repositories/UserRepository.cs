using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal sealed class UserRepository : IUserRepository
{
    private readonly HabitTrackerDbContext _dbContext;

    public UserRepository(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetByIdAsync(int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Users.FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        string normalized = email.Trim().ToLowerInvariant();
        return await _dbContext.Users.FirstOrDefaultAsync(user => user.Email == normalized, cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
    {
        string normalized = email.Trim().ToLowerInvariant();
        return await _dbContext.Users.AnyAsync(user => user.Email == normalized, cancellationToken);
    }

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetPageAsync(
        string? search, UserRole? role, int page, int pageSize, CancellationToken cancellationToken)
    {
        IQueryable<User> query = _dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(user =>
                user.Email.Contains(term) || user.NickName.ToLower().Contains(term));
        }

        if (role is not null)
        {
            query = query.Where(user => user.Role == role);
        }

        return await query
            .OrderBy(user => user.Id)
            .ToPageAsync(page, pageSize, cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    public void Remove(User user)
    {
        // Goals, habits, completions and sessions are removed by ON DELETE CASCADE.
        _dbContext.Users.Remove(user);
    }
}
