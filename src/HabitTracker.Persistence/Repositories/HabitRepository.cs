using HabitTracker.Application.Interfaces;
using HabitTracker.Domain;
using HabitTracker.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace HabitTracker.Persistence.Repositories;

internal sealed class HabitRepository : IHabitRepository
{
    private readonly HabitTrackerDbContext _dbContext;

    public HabitRepository(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Habit?> GetByIdAsync(int userId, int goalId, int habitId, CancellationToken cancellationToken)
    {
        // The habit must belong to the goal from the URL, and the goal to the user.
        return await _dbContext.Habits
            .FirstOrDefaultAsync(
                habit => habit.Id == habitId
                    && habit.GoalId == goalId
                    && habit.Goal.UserId == userId,
                cancellationToken);
    }

    public async Task<bool> ExistsAsync(int userId, int goalId, int habitId, CancellationToken cancellationToken)
    {
        return await _dbContext.Habits
            .AnyAsync(
                habit => habit.Id == habitId
                    && habit.GoalId == goalId
                    && habit.Goal.UserId == userId,
                cancellationToken);
    }

    public async Task<(IReadOnlyList<Habit> Items, int TotalCount)> GetPageByGoalIdAsync(
        int goalId,
        string? search,
        decimal? minDailyReward,
        decimal? maxDailyReward,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        IQueryable<Habit> query = _dbContext.Habits
            .AsNoTracking()
            .Where(habit => habit.GoalId == goalId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(habit =>
                habit.Name.ToLower().Contains(term)
                || (habit.Description != null && habit.Description.ToLower().Contains(term)));
        }

        if (minDailyReward.HasValue)
        {
            query = query.Where(habit => habit.DailyReward >= minDailyReward.Value);
        }

        if (maxDailyReward.HasValue)
        {
            query = query.Where(habit => habit.DailyReward <= maxDailyReward.Value);
        }

        return await query
            .OrderBy(habit => habit.Id)
            .ToPageAsync(page, pageSize, cancellationToken);
    }

    public async Task<IReadOnlyList<Habit>> GetAllWithCompletionsByUserIdAsync(
        int userId, CancellationToken cancellationToken)
    {
        return await _dbContext.Habits
            .AsNoTracking()
            .Include(habit => habit.Goal)
            .Include(habit => habit.HabitCompletions)
            .Where(habit => habit.Goal.UserId == userId)
            .OrderBy(habit => habit.GoalId)
            .ThenBy(habit => habit.Id)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Habit habit, CancellationToken cancellationToken)
    {
        await _dbContext.Habits.AddAsync(habit, cancellationToken);
    }

    public void Remove(Habit habit)
    {
        _dbContext.Habits.Remove(habit);
    }
}
