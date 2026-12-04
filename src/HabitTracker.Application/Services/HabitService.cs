using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Habits;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

public sealed class HabitService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IHabitRepository _habitRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public HabitService(
        IGoalRepository goalRepository,
        IHabitRepository habitRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _goalRepository = goalRepository;
        _habitRepository = habitRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    // Returns null when the goal doesn't exist (or isn't the user's) -> 404.
    public async Task<PagedResponse<HabitResponse>?> GetAllAsync(
        int goalId, HabitQuery query, CancellationToken cancellationToken)
    {
        if (!await _goalRepository.ExistsAsync(_currentUser.UserId, goalId, cancellationToken))
        {
            return null;
        }

        var (habits, totalCount) = await _habitRepository.GetPageByGoalIdAsync(
            goalId,
            query.Search,
            query.MinDailyReward,
            query.MaxDailyReward,
            query.Page,
            query.PageSize,
            cancellationToken);

        return new PagedResponse<HabitResponse>
        {
            Items = habits.Select(habit => ToResponse(habit)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<HabitResponse?> GetByIdAsync(int goalId, int habitId, CancellationToken cancellationToken)
    {
        Habit? habit = await _habitRepository.GetByIdAsync(_currentUser.UserId, goalId, habitId, cancellationToken);
        if (habit is null)
        {
            return null;
        }

        return ToResponse(habit);
    }

    public async Task<HabitResponse?> CreateAsync(
        int goalId, CreateHabitRequest request, CancellationToken cancellationToken)
    {
        if (!await _goalRepository.ExistsAsync(_currentUser.UserId, goalId, cancellationToken))
        {
            return null;
        }

        Habit habit = new Habit(
            goalId,
            request.Name,
            request.Description,
            request.DailyReward!.Value,
            request.WeeklyReward);

        await _habitRepository.AddAsync(habit, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(habit);
    }

    public async Task<HabitResponse?> UpdateAsync(
        int goalId, int habitId, UpdateHabitRequest request, CancellationToken cancellationToken)
    {
        Habit? habit = await _habitRepository.GetByIdAsync(_currentUser.UserId, goalId, habitId, cancellationToken);
        if (habit is null)
        {
            return null;
        }

        habit.ChangeName(request.Name);
        habit.ChangeDescription(request.Description);
        habit.ChangeDailyReward(request.DailyReward!.Value);
        habit.ChangeWeeklyReward(request.WeeklyReward);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(habit);
    }

    public async Task<bool> DeleteAsync(int goalId, int habitId, CancellationToken cancellationToken)
    {
        Habit? habit = await _habitRepository.GetByIdAsync(_currentUser.UserId, goalId, habitId, cancellationToken);
        if (habit is null)
        {
            return false;
        }

        _habitRepository.Remove(habit);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static HabitResponse ToResponse(Habit habit)
    {
        return new HabitResponse
        {
            Id = habit.Id,
            GoalId = habit.GoalId,
            Name = habit.Name,
            Description = habit.Description,
            DailyReward = habit.DailyReward,
            WeeklyReward = habit.WeeklyReward
        };
    }
}
