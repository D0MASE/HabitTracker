using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal sealed class HabitCompletionRepository : IHabitCompletionRepository
{
    private readonly HabitTrackerDbContext _dbContext;

    public HabitCompletionRepository(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HabitCompletion?> GetByIdAsync(
        int userId, int goalId, int habitId, int completionId, CancellationToken cancellationToken)
    {
        return await _dbContext.HabitCompletions
            .FirstOrDefaultAsync(
                completion => completion.Id == completionId
                    && completion.HabitId == habitId
                    && completion.Habit.GoalId == goalId
                    && completion.Habit.Goal.UserId == userId,
                cancellationToken);
    }

    public async Task<bool> ExistsOnDateAsync(int habitId, DateOnly date, CancellationToken cancellationToken)
    {
        return await _dbContext.HabitCompletions
            .AnyAsync(completion => completion.HabitId == habitId && completion.Date == date, cancellationToken);
    }

    public async Task<(IReadOnlyList<HabitCompletion> Items, int TotalCount)> GetPageByHabitIdAsync(
        int habitId, DateOnly? from, DateOnly? to, int page, int pageSize, CancellationToken cancellationToken)
    {
        IQueryable<HabitCompletion> query = _dbContext.HabitCompletions
            .AsNoTracking()
            .Where(completion => completion.HabitId == habitId);

        if (from.HasValue)
        {
            query = query.Where(completion => completion.Date >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(completion => completion.Date <= to.Value);
        }

        // Newest first; Id as a tie-breaker keeps the order stable.
        return await query
            .OrderByDescending(completion => completion.Date)
            .ThenBy(completion => completion.Id)
            .ToPageAsync(page, pageSize, cancellationToken);
    }

    public async Task AddAsync(HabitCompletion completion, CancellationToken cancellationToken)
    {
        await _dbContext.HabitCompletions.AddAsync(completion, cancellationToken);
    }

    public void Remove(HabitCompletion completion)
    {
        _dbContext.HabitCompletions.Remove(completion);
    }
}
