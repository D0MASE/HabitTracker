using HabitTracker.Application.Interfaces;
using HabitTracker.Application.Models;
using HabitTracker.Application.Models.Moderation;
using HabitTracker.Domain;

namespace HabitTracker.Application.Services;

/// <summary>
/// Content moderation over ALL users' goals. Only reachable through endpoints
/// with the "ModeratorOrAdmin" policy; regular users get 403.
/// </summary>
public sealed class ModerationService
{
    private readonly IGoalRepository _goalRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ModerationService(IGoalRepository goalRepository, IUnitOfWork unitOfWork)
    {
        _goalRepository = goalRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResponse<ModerationGoalResponse>> GetGoalsAsync(
        ModerationGoalQuery query, CancellationToken cancellationToken)
    {
        var (goals, totalCount) = await _goalRepository.GetPageForModerationAsync(
            query.UserId, query.Search, query.Page, query.PageSize, cancellationToken);

        return new PagedResponse<ModerationGoalResponse>
        {
            Items = goals.Select(ToResponse).ToList(),
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> DeleteGoalAsync(int goalId, CancellationToken cancellationToken)
    {
        Goal? goal = await _goalRepository.GetByIdForModerationAsync(goalId, cancellationToken);
        if (goal is null)
        {
            return false;
        }

        _goalRepository.Remove(goal);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ModerationGoalResponse ToResponse(Goal goal)
    {
        return new ModerationGoalResponse
        {
            Id = goal.Id,
            Name = goal.Name,
            Description = goal.Description,
            OwnerId = goal.UserId,
            OwnerNickName = goal.User.NickName
        };
    }
}
