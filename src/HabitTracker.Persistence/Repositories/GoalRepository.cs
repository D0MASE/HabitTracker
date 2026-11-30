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
    public async Task AddAsync(Goal goal, CancellationToken cancellationToken)
    {
        await _dbContext.Goals
            .AddAsync(goal, cancellationToken);
    }

    public async Task<Goal?> GetByIdAsync(int goalId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals
            .FirstOrDefaultAsync(goal => goal.Id == goalId, cancellationToken);
    }

    public async Task<(IReadOnlyList<Goal> Items, int TotalCount)> GetPageByUserIdAsync(int userId, int page, int pageSize, CancellationToken cancellationToken)
    {
        IQueryable<Goal> query = _dbContext.Goals
            .Where(goal => goal.UserId == userId);

        int totalCount = await query.CountAsync(cancellationToken);

        List<Goal> items = await query
            .OrderBy(goal => goal.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Remove(Goal goal)
    {
        _dbContext.Goals.Remove(goal);
    }
}
