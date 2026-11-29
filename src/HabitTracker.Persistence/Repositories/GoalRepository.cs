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

    public async Task<IReadOnlyList<Goal>> GetByUserIdAsync(int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Goals
            .Where(goal => goal.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    public void Remove(Goal goal)
    {
        _dbContext.Goals.Remove(goal);
    }
}
