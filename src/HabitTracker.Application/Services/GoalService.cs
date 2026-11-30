using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Goals;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

public sealed class GoalService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GoalService(IGoalRepository goalRepository, IUnitOfWork unitOfWork)
    {
        _goalRepository = goalRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<GoalResponse?> GetByIdAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(goalId, cancellationToken);

        if (goal is null)
        {
            return null;
        }

        return ToResponse(goal);
    }

    public async Task<GoalResponse> CreateAsync(int userId, CreateGoalRequest request, CancellationToken cancellationToken)
    {
        Goal goal = new Goal(userId, request.Name, request.Description);

        await _goalRepository.AddAsync(goal, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(goal);
    }
    public async Task<bool> DeleteAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(goalId, cancellationToken);
        if (goal is null)
        {
            return false;
        }
        _goalRepository.Remove(goal);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<GoalResponse?> UpdateAsync(int goalId, UpdateGoalRequest request, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdAsync(goalId, cancellationToken);
        if (goal is null)
        {
            return null;
        }

        goal.ChangeName(request.Name);
        goal.ChangeDescription(request.Description);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(goal);
    }

    public async Task<PagedResponse<GoalResponse>> GetAllAsync(
    int userId, GoalQuery query, CancellationToken cancellationToken)
    {
        var (goals, totalCount) = await _goalRepository.GetPageByUserIdAsync(
            userId, query.Page, query.PageSize, cancellationToken);

        return new PagedResponse<GoalResponse>
        {
            Items = goals.Select(goal => ToResponse(goal)).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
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
