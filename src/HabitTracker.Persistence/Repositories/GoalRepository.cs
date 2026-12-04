using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal sealed class GoalRepository : IGoalRepository
{
    private readonly HabitTrackerDbContext _dbContext;

    public GoalRepository(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Goal?> GetByIdAsync(int userId, int goalId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals
            .FirstOrDefaultAsync(goal => goal.Id == goalId && goal.UserId == userId, cancellationToken);
    }

    public async Task<bool> ExistsAsync(int userId, int goalId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals
            .AnyAsync(goal => goal.Id == goalId && goal.UserId == userId, cancellationToken);
    }

    public async Task<int> CountByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals.CountAsync(goal => goal.UserId == userId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageByUserIdAsync(
        int userId, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        IQueryable<Goal> query = _dbContext.Goals
            .AsNoTracking()
            .Where(goal => goal.UserId == userId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Filtering happens in SQL (WHERE ...), the value is sent as a parameter -> no SQL injection.
            string term = search.Trim().ToLower();
            query = query.Where(goal =>
                goal.Name.ToLower().Contains(term)
                || (goal.Description != null && goal.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(goal => goal.Id)
            .ToPageAsync(page, pageSize, cancellationToken);
    }

    public async Task<Goal?> GetByIdForModerationAsync(int goalId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals.FirstOrDefaultAsync(goal => goal.Id == goalId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageForModerationAsync(
        int? userId, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        IQueryable<Goal> query = _dbContext.Goals
            .AsNoTracking()
            .Include(goal => goal.User);

        if (userId is not null)
        {
            query = query.Where(goal => goal.UserId == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(goal =>
                goal.Name.ToLower().Contains(term)
                || (goal.Description != null && goal.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(goal => goal.Id)
            .ToPageAsync(page, pageSize, cancellationToken);
    }

    public async Task AddAsync(Goal goal, CancellationToken cancellationToken)
    {
        await _dbContext.Goals.AddAsync(goal, cancellationToken);
    }

    public void Remove(Goal goal)
    {
        _dbContext.Goals.Remove(goal);
    }
}
