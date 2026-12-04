using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Goals;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

public sealed class GoalService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public GoalService(IGoalRepository goalRepository, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _goalRepository = goalRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PagedResponse<GoalResponse>> GetAllAsync(GoalQuery query, CancellationToken cancellationToken)
    {
        var (goals, totalCount) = await _goalRepository.GetPageByUserIdAsync(
            _currentUser.UserId, query.Search, query.Page, query.PageSize, cancellationToken);

        return new PagedResponse<GoalResponse>
        {
            Items = goals.Select(goal => ToResponse(goal)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<GoalResponse?> GetByIdAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(_currentUser.UserId, goalId, cancellationToken);
        if (goal is null)
        {
            return null;
        }

        return ToResponse(goal);
    }

    public async Task<GoalResponse> CreateAsync(CreateGoalRequest request, CancellationToken cancellationToken)
    {
        Goal goal = new Goal(_currentUser.UserId, request.Name, request.Description);

        await _goalRepository.AddAsync(goal, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(goal);
    }

    public async Task<GoalResponse?> UpdateAsync(int goalId, UpdateGoalRequest request, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(_currentUser.UserId, goalId, cancellationToken);
        if (goal is null)
        {
            return null;
        }

        goal.ChangeName(request.Name);
        goal.ChangeDescription(request.Description);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(goal);
    }

    public async Task<bool> DeleteAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(_currentUser.UserId, goalId, cancellationToken);
        if (goal is null)
        {
            return false;
        }

        // Habits and their completions are removed by the database (ON DELETE CASCADE).
        _goalRepository.Remove(goal);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static GoalResponse ToResponse(Goal goal)
    {
        return new GoalResponse
        {
            Id = goal.Id,
            Name = goal.Name,
            Description = goal.Description
        };
    }
}
